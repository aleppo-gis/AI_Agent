// ---------- وظائف مساعدة للتعامل مع المحادثة ----------
// الدوال التالية متاحة للاستدعاء من C# عبر ExecuteScriptAsync أو من WebView2 postMessage

// تحويل Markdown إلى HTML مع marked

const INITIAL_ASSISTANT_TEXT = "جاري تجهيز الرد ";

function renderMarkdown(md) {
    try {
        if (typeof marked !== 'undefined') {
            return marked.parse(md || '');
        }
    } catch (e) {
    }
    return escapeHtml(md || '');
}

function escapeHtml(str) {
    if (!str) return '';
    return str.replace(/[&<>"']/g, function (m) {
        return ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[m];
    });
}

function createMessageElement(role, htmlContent) {
    const div = document.createElement('div');
    div.className = 'msg ' + role + ' new';
    div.innerHTML = htmlContent;
    setTimeout(() => div.classList.remove('new'), 300);
    return div;
}

// إضافة رسالة جديدة (user أو assistant)
function addMessage(role, markdownText) {
    const chat = document.getElementById('chat');
    if (!chat) return;
    const html = renderMarkdown(markdownText);
    const el = createMessageElement(role, html);
    // احفظ النص الخام في attribute لتسهيل التحديث الجزئي لاحقاً
    el.setAttribute('data-raw-md', markdownText || '');
    chat.appendChild(el);
    // تلوين الأكواد داخل الرسالة
    el.querySelectorAll('pre code').forEach((block) => {
        try { hljs.highlightElement(block); } catch (e) { }
    });
    chat.scrollTop = chat.scrollHeight;
}

// استبدال آخر رسالة بالكامل
function updateLastMessage(markdownText) {
    const chat = document.getElementById('chat');
    if (!chat) return;
    const last = chat.lastElementChild;
    if (!last) {
        addMessage('assistant', markdownText);
        return;
    }
    last.setAttribute('data-raw-md', markdownText || '');
    last.innerHTML = renderMarkdown(markdownText || '');
    last.querySelectorAll('pre code').forEach((block) => {
        try { hljs.highlightElement(block); } catch (e) { }
    });
    chat.scrollTop = chat.scrollHeight;
}

// إلحاق نص جزئي إلى آخر رسالة (مفيد للتدفق streaming)
function appendToLastMessage(partialMarkdown) {
    const chat = document.getElementById('chat');
    if (!chat) return;
    let last = chat.lastElementChild;
    if (!last || !last.classList.contains('assistant')) {
        // إذا لا توجد رسالة مساعد حالياً، أنشئ واحدة جديدة
        addMessage('assistant', partialMarkdown);
        return;
    }
    const rawKey = 'data-raw-md';
    let raw = last.getAttribute(rawKey) || '';
    raw += partialMarkdown || '';
    last.setAttribute(rawKey, raw);
    last.innerHTML = renderMarkdown(raw);
    last.querySelectorAll('pre code').forEach((block) => {
        try { hljs.highlightElement(block); } catch (e) { }
    });
    chat.scrollTop = chat.scrollHeight;
}

// مسح المحادثة
function clearChat() {
    const chat = document.getElementById('chat');
    if (!chat) return;
    chat.innerHTML = '';
}

// دالة مساعدة لتحويل نص إلى سلسلة JS آمنة
function jsEscape(s) {
    if (s == null) return "''";
    return "'" + s.replace(/\\/g, '\\\\').replace(/'/g, "\\'").replace(/\r/g, '').replace(/\n/g, '\\n') + "'";
}


// ---------- دوال التفكير ----------
let _thinkBlock = null;
let _isThinking = false;

function startThinkBlock() {
    const chat = document.getElementById('chat');
    if (!chat) return;

    _isThinking = true;
    _thinkBlock = document.createElement('div');
    _thinkBlock.className = 'think-block';
    _thinkBlock.innerHTML = `
        <div class="think-header" onclick="toggleThink(this)">
            <span class="think-spinner"></span>
            <span class="think-label">جاري التفكير...</span>
            <span class="think-arrow">▾</span>
        </div>
        <div class="think-content"></div>
    `;

    // أدرجه قبل آخر رسالة assistant (الفارغة التي تنتظر الرد)
    const last = chat.lastElementChild;
    if (last) chat.insertBefore(_thinkBlock, last);
    else chat.appendChild(_thinkBlock);

    chat.scrollTop = chat.scrollHeight;
}

function appendToThinkBlock(text) {
    if (!_thinkBlock) return;
    const content = _thinkBlock.querySelector('.think-content');
    if (content) {
        content.textContent += text;
        content.scrollTop = content.scrollHeight;
    }
}

function endThinkBlock() {
    _isThinking = false;
    if (_thinkBlock) {
        const header = _thinkBlock.querySelector('.think-header');
        const label = _thinkBlock.querySelector('.think-label');
        const arrow = _thinkBlock.querySelector('.think-arrow');
        const spinner = _thinkBlock.querySelector('.think-spinner');

        if (spinner) spinner.style.display = 'none';
        if (label) label.textContent = 'التفكير (اضغط للعرض)';
        if (arrow) arrow.textContent = '▸';
        // أطوِ التفكير تلقائياً بعد الانتهاء
        _thinkBlock.classList.add('collapsed');
        _thinkBlock = null;
    }
}

function toggleThink(headerEl) {
    const block = headerEl.closest('.think-block');
    if (!block) return;
    const collapsed = block.classList.toggle('collapsed');
    const label = block.querySelector('.think-label');
    const arrow = block.querySelector('.think-arrow');
    if (label) label.textContent = collapsed ? 'التفكير (اضغط للعرض)' : 'التفكير';
    if (arrow) arrow.textContent = collapsed ? '▸' : '▾';
}


// ---------- تفاعل الواجهة: زر الإرسال ومنطق الإرسال ----------
function onSendClicked() {
    const textarea = document.getElementById('prompt');
    const sendBtn = document.getElementById('btnSend');
    const text = textarea.value.trim();
    if (!text) return;

    // أضف رسالة المستخدم إلى الواجهة فوراً
    addMessage('user', text);

    // أضف رسالة مساعد فارغة لتبدأ التدفق
    addMessage('assistant', '');
    updateLastMessage(`<span id="loadingText">${INITIAL_ASSISTANT_TEXT}</span><span class="typing-dots"></span>`);


    // تعطيل الإدخال أثناء الإرسال
    textarea.value = '';
    textarea.disabled = true;
    sendBtn.disabled = true;

    // إرسال رسالة إلى المضيف (C# WebView2) عبر postMessage
    const payload = { type: 'send', text: text };
    if (window.chrome && window.chrome.webview && typeof window.chrome.webview.postMessage === 'function') {
        try {
            window.chrome.webview.postMessage(payload);
        } catch (e) {
            appendToLastMessage('\n\n**خطأ:** لم أتمكن من إرسال الرسالة إلى المضيف.');
            textarea.disabled = false;
            sendBtn.disabled = false;
        }
    } else {
        appendToLastMessage('\n\n(بيئة المتصفح: لا يوجد مضيف WebView2. هذه رسالة تجريبية.)');
        textarea.disabled = false;
        sendBtn.disabled = false;
    }
}

// دالة تُستدعى عند انتهاء التوليد أو عند حدوث خطأ
function onHostDone(type, message) {
    const textarea = document.getElementById('prompt');
    const sendBtn = document.getElementById('btnSend');

    if (type === 'error') {
        appendToLastMessage('\n\n**خطأ من المضيف:** ' + (message || ''));
    }
    textarea.disabled = false;
    sendBtn.disabled = false;
    textarea.focus();
}

// استقبال رسائل من المضيف عبر window.chrome.webview.addEventListener
function setupHostListener() {
    if (window.chrome && window.chrome.webview && typeof window.chrome.webview.addEventListener === 'function') {
        window.chrome.webview.addEventListener('message', event => {
            try {
                const data = event.data;
                if (!data || !data.type) return;

                if (data.type === 'think_start') {
                    // ابدأ صندوق التفكير
                    startThinkBlock();

                } else if (data.type === 'think_end') {
                    // أنهِ وأطوِ صندوق التفكير
                    endThinkBlock();

                } else if (data.type === 'token' && typeof data.text === 'string') {
                    const chat = document.getElementById('chat');
                    const last = chat.lastElementChild;

                    // إذا كانت الرسالة تحتوي النص الابتدائي، امسحه
                    if (last) {
                        const raw = last.getAttribute('data-raw-md');
                        if (raw && raw.includes(INITIAL_ASSISTANT_TEXT)) {
                            updateLastMessage(""); // امسح النص الابتدائي
                        }
                    }


                    if (_isThinking) {
                        // token ينتمي لمرحلة التفكير
                        appendToThinkBlock(data.text);
                    } else {
                        // token ينتمي للرد النهائي
                        appendToLastMessage(data.text);
                    }

                } else if (data.type === 'done') {
                    // للأمان: أنهِ التفكير إذا لم يصل think_end
                    endThinkBlock();
                    onHostDone('done');

                } else if (data.type === 'error') {
                    endThinkBlock();
                    onHostDone('error', data.message || '');

                } else if (data.type === 'replace_last' && typeof data.text === 'string') {
                    updateLastMessage(data.text);
                }

            } catch (e) {
                console.error('host message handler error', e);
            }
        });
    }
}

// تهيئة عند تحميل الصفحة
document.addEventListener('DOMContentLoaded', function () {
    // إعداد marked
    if (typeof marked !== 'undefined') {
        marked.setOptions({ gfm: true, breaks: true });
    }
    // إعداد highlight.js إن وُجد
    if (typeof hljs !== 'undefined') {
        // يمكن تسجيل لغات هنا إذا لزم
    }

    // ربط أحداث الواجهة
    document.getElementById('btnSend').addEventListener('click', onSendClicked);
    document.getElementById('btnStop').addEventListener('click', () => {
        window.chrome.webview.postMessage({ type: 'stop' });
    });

    document.getElementById('prompt').addEventListener('keydown', function (e) {
        if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
            e.preventDefault();
            onSendClicked();
        }
    });

    setupHostListener();
});

// تصدير الدوال إلى window لتسهيل الاستدعاء من C#
window.addMessage = addMessage;
window.appendToLastMessage = appendToLastMessage;
window.updateLastMessage = updateLastMessage;
window.clearChat = clearChat;
window.onHostDone = onHostDone;
window.toggleThink = toggleThink;