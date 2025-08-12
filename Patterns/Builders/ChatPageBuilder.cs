using System.Text;
using System.Linq;
using SocketWebServer;
using Patterns.Themes;

namespace Patterns.Builders
{
    public class ChatPageBuilder
    {
        private ChatTheme _theme = ThemeRegistry.Get("light");
        private List<ChatRoom> _rooms = new();
        private ChatRoom? _active;
        private string _username = "Anonymous";
        private string _clientId = string.Empty;
        private bool _includeMessageForm = false;
    private string _currentThemeName = "light";
    private string _bgImage = string.Empty; // file name under /chatimg

    public ChatPageBuilder WithTheme(string name) {
            // Restrict to light/dark to make theme changes impactful with backgrounds present
            if (name != "light" && name != "dark") name = "light";
            _currentThemeName = name; _theme = ThemeRegistry.Get(name); return this; }
        public ChatPageBuilder WithRooms(List<ChatRoom> rooms) { _rooms = rooms; return this; }
        public ChatPageBuilder WithActive(ChatRoom? room) { _active = room; return this; }
        public ChatPageBuilder WithUser(string username) { _username = username; return this; }
        public ChatPageBuilder WithClient(string clientId) { _clientId = clientId; return this; }
        public ChatPageBuilder ShowForm(bool show) { _includeMessageForm = show; return this; }
    public ChatPageBuilder WithBackground(string? bgFile) { _bgImage = bgFile ?? string.Empty; return this; }

        public string Build()
        {
            var sbRooms = new StringBuilder();
            foreach (var r in _rooms)
            {
                string status = r.IsOnline() ? "online" : "offline";
                string active = _active != null && _active.Id == r.Id ? " active" : string.Empty;
                sbRooms.AppendLine($"<li class='{status}{active}'><a href='/chat/{r.Id}'>{r.Name}</a> <span class='status'>({status})</span></li>");
            }

            string messagesHtml = "<div class='empty-messages'>Select a room to start chatting</div>";
            if (_active != null)
            {
                if (_active.Messages.Any())
                {
                    var mb = new StringBuilder();
                    foreach (var m in _active.Messages)
                    {
                        string avatarTag = string.IsNullOrEmpty(m.Avatar) ? "" : $"<img class='avatar' src='/img/{m.Avatar}' alt='av'>";
                        mb.AppendLine($"<div class='message'>{avatarTag}<div class='msg-body'><span class='username'>{m.Username}:</span> <span class='text'>{m.Message}</span><span class='time'>{m.Time:HH:mm:ss}</span></div></div>");
                    }
                    messagesHtml = mb.ToString();
                }
                else
                {
                    messagesHtml = "<div class='empty-messages'>No messages yet. Start the conversation!</div>";
                }
            }

            string form = string.Empty;
            string activeRoomId = string.Empty;
            string activeRoomName = "Select a chat room";
            if (_active != null && _includeMessageForm)
            {
                activeRoomId = _active.Id;
                activeRoomName = _active.Name;
                form = "<form class='message-form' id='message-form'>" +
                       "<input type='text' name='message' id='message-input' class='message-input' placeholder='Type your message...' required>" +
                       "<button type='submit' class='send-button'>Send</button></form>";
            }
            else if (_active != null)
            {
                activeRoomId = _active.Id;
                activeRoomName = _active.Name;
            }

            // Base template lấy từ chat.html rồi thay css nền/màu động (đơn giản: inline style override root)
            var template = System.IO.File.ReadAllText("wwwroot/chat.html");

            // Inject theme by appending a small style block (non-destructive)
            string bgPath = string.IsNullOrEmpty(_bgImage) ? string.Empty : _bgImage;
            // allow subpaths like processed/xxx.jpg saved in cookie
            string encodedBg = string.Empty;
            if (!string.IsNullOrEmpty(bgPath))
            {
                // Encode each segment to avoid breaking slashes
                var segments = bgPath.Split(new[]{'/'}, StringSplitOptions.RemoveEmptyEntries)
                                     .Select(s => SafeSegmentEncode(s));
                encodedBg = string.Join("/", segments);
            }
            bool hasCustomBg = !string.IsNullOrEmpty(encodedBg);
            string cacheBuster = DateTime.Now.Ticks.ToString();
            string bgCss = hasCustomBg ? $"url('/chatimg/{encodedBg}?v={cacheBuster}') center/cover fixed, {_theme.BackgroundGradient}" : _theme.BackgroundGradient;
            // Choose derived colors for borders and muted text based on text brightness
            var isLightText = NeedsDarkOverlay(_theme.TextColor); // light text -> dark overlay
            var borderColor = isLightText ? "rgba(255,255,255,0.12)" : "rgba(0,0,0,0.12)";
            var muted = isLightText ? "#bdc3c7" : "#888";
            var themeCss = $"<style>:root {{ --primary:{_theme.Primary}; --accent:{_theme.Accent}; --bg-gradient:{_theme.BackgroundGradient}; --msg-odd:{_theme.MessageOddBg}; --msg-even:{_theme.MessageEvenBg}; --text-color:{_theme.TextColor}; --panel-bg:{_theme.MessageEvenBg}; --panel-alt-bg:{_theme.MessageOddBg}; --border-color:{borderColor}; --link-color:{_theme.Accent}; --link-hover:{_theme.Primary}; --button-bg1:{_theme.Primary}; --button-bg2:{_theme.Accent}; --button-text:#fff; --muted:{muted}; }} body {{ background: {bgCss}; color: var(--text-color); }} .message:nth-child(odd){{background:var(--msg-odd);}} .message:nth-child(even){{background:var(--msg-even);}} h1,h2,.username{{color:var(--primary);}} .message{{display:flex;gap:10px;align-items:flex-start;}} .message img.avatar{{width:40px;height:40px;border-radius:50%;object-fit:cover;box-shadow:0 0 0 2px var(--accent);}} .message .msg-body{{flex:1;color:var(--text-color);}} .message .msg-body .text, .message .msg-body .time{{color:var(--text-color);}} a{{color:var(--link-color);}}</style>";

            // If custom background is set, make panels semi-transparent so the background is visible
            if (hasCustomBg)
            {
                string panelBg = NeedsDarkOverlay(_theme.TextColor) ? "rgba(0,0,0,0.35)" : "rgba(255,255,255,0.85)";
                string panelBorder = NeedsDarkOverlay(_theme.TextColor) ? "rgba(255,255,255,0.15)" : "rgba(0,0,0,0.1)";
                themeCss += $"<style>.room-list,.chat-box{{background:{panelBg} !important;}} .chat-header{{background:{panelBg} !important; border-bottom:2px solid {panelBorder} !important;}} .messages{{background:transparent !important;}} .room-list li a, .status, .time, .text{{color:var(--text-color);}}</style>";
            }

            // Theme switcher HTML (simple form using JS + cookie)
            // Build theme options dynamically from ThemeRegistry
            var options = new StringBuilder();
            foreach (var name in new[]{"light","dark"})
            {
                var selected = name == _currentThemeName ? " selected" : string.Empty;
                var label = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name);
                options.Append($"<option value='{name}'{selected}>{label}</option>");
            }
            string switcher = @"<div style='margin:10px 0;display:flex;gap:8px;align-items:center;'>
                <label style='font-weight:bold;color:var(--text-color)'>Theme:</label>
                <select id='themeSelect' style='padding:6px 10px;border-radius:6px;border:1px solid #ccc;'>" + options.ToString() + @"</select>
            </div>
            <script>
            (function(){
               const sel = document.getElementById('themeSelect');
               sel.addEventListener('change', function(){
                   const val = sel.value;
                   document.cookie = 'chat_theme=' + val + '; Path=/; Max-Age=' + (30*24*3600);
                   const url = new URL(window.location.href);
                   url.searchParams.set('theme', val);
                   window.location.href = url.toString();
               });
            })();
            </script>";

                        // Customization UI (avatar + background)
                        string customize = @"<div style='margin:10px 0;display:flex;gap:12px;flex-wrap:wrap'>
                            <button id='btnPickAvatar' style='padding:6px 10px;border-radius:6px;border:1px solid #ccc'>Choose Avatar</button>
                            <button id='btnPickBg' style='padding:6px 10px;border-radius:6px;border:1px solid #ccc'>Choose Background</button>
                        </div>
                        <div id='assetPicker' style='display:none;gap:10px;flex-wrap:wrap;padding:10px;border:1px solid #ccc;border-radius:8px;background:rgba(0,0,0,0.03)'></div>
                        <script>
                        (function(){
                            const picker = document.getElementById('assetPicker');
                            function loadAssets(){
                                const endpoint = picker.dataset.mode==='avatar' ? '/api/assets/img' : '/api/assets/chatimg';
                                fetch(endpoint).then(r=>r.json()).then(list=>{
                                    picker.innerHTML = '';
                                    list.forEach(f=>{
                                        const img = document.createElement('img');
                                        const src = picker.dataset.mode==='avatar' ? ('/img/' + encodeURIComponent(f)) : ('/chatimg/' + encodeURIComponent(f));
                                        img.src = src;
                                        img.style.width='120px'; img.style.height='70px'; img.style.objectFit='cover'; img.style.borderRadius='8px'; img.style.cursor='pointer'; img.title=f;
                                        img.addEventListener('click', ()=>{
                                            if (picker.dataset.mode==='avatar') {
                                                const fd = new URLSearchParams(); fd.append('file', f);
                                                fetch('/api/me/avatar', {method:'POST', headers:{'Content-Type':'application/x-www-form-urlencoded'}, body: fd, credentials:'same-origin'})
                                                    .then(()=>{ const u=new URL(window.location.href); u.searchParams.set('_', Date.now()); window.location.href=u.toString(); });
                                            } else {
                                                const fd = new URLSearchParams(); fd.append('file', f);
                                                fetch('/api/me/chatbg', {method:'POST', headers:{'Content-Type':'application/x-www-form-urlencoded'}, body: fd, credentials:'same-origin'})
                                                    .then(()=>{ const u=new URL(window.location.href); u.searchParams.set('_', Date.now()); window.location.href=u.toString(); });
                                            }
                                        });
                                        picker.appendChild(img);
                                    });
                                });
                            }
                            function togglePicker(mode){
                                const isOpen = picker.style.display !== 'none' && picker.style.display !== '';
                                const sameMode = picker.dataset.mode === mode;
                                if (isOpen && sameMode) {
                                    picker.style.display = 'none';
                                    picker.dataset.mode = '';
                                    return;
                                }
                                picker.dataset.mode = mode;
                                picker.style.display = 'flex';
                                loadAssets();
                            }
                            document.getElementById('btnPickAvatar').addEventListener('click', (e)=>{ e.stopPropagation(); togglePicker('avatar'); });
                            document.getElementById('btnPickBg').addEventListener('click', (e)=>{ e.stopPropagation(); togglePicker('bg'); });
                            // Click outside to close
                            document.addEventListener('click', (e)=>{
                                if (!picker.contains(e.target) && e.target.id !== 'btnPickAvatar' && e.target.id !== 'btnPickBg'){
                                    picker.style.display = 'none';
                                    picker.dataset.mode = '';
                                }
                            });
                        })();
                        </script>";

                        string final = template
                .Replace("{{roomList}}", sbRooms.ToString())
                .Replace("{{roomName}}", activeRoomName)
                .Replace("{{messages}}", messagesHtml)
                                .Replace("{{messageForm}}", form)
                .Replace("{{username}}", _username)
                .Replace("{{clientId}}", _clientId)
                .Replace("{{roomId}}", activeRoomId)
                                .Replace("{{themeSwitcher}}", switcher + customize);

            // Chèn theme trước thẻ </head>
            int headClose = final.IndexOf("</head>", System.StringComparison.OrdinalIgnoreCase);
            if (headClose > 0)
            {
                final = final.Insert(headClose, themeCss);
            }
            else
            {
                final = themeCss + final;
            }
            return final;
        }

        private static string SafeSegmentEncode(string input)
        {
            // Encode like encodeURIComponent but keep () unencoded; also convert spaces to %20 and keep plus as literal '+'
            var encoded = Uri.EscapeDataString(input)
                .Replace("%28", "(")
                .Replace("%29", ")")
                .Replace("%2B", "+");
            return encoded;
        }

        private static bool NeedsDarkOverlay(string hexTextColor)
        {
            // If text color is light, use dark overlay; if text is dark, use light overlay
            if (string.IsNullOrEmpty(hexTextColor) || !hexTextColor.StartsWith('#') || (hexTextColor.Length != 4 && hexTextColor.Length != 7))
                return true; // default to dark overlay
            int r, g, b;
            if (hexTextColor.Length == 4)
            {
                r = Convert.ToInt32(new string(hexTextColor[1], 2), 16);
                g = Convert.ToInt32(new string(hexTextColor[2], 2), 16);
                b = Convert.ToInt32(new string(hexTextColor[3], 2), 16);
            }
            else
            {
                r = Convert.ToInt32(hexTextColor.Substring(1, 2), 16);
                g = Convert.ToInt32(hexTextColor.Substring(3, 2), 16);
                b = Convert.ToInt32(hexTextColor.Substring(5, 2), 16);
            }
            // Perceived brightness
            double brightness = (r * 299 + g * 587 + b * 114) / 255000.0; // 0..1
            return brightness > 0.6; // if text is light -> need dark overlay
        }
    }
}
