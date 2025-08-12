using System.Collections.Generic;

namespace Patterns.Themes
{
    public class ChatTheme
    {
        public string Name { get; }
        public string BackgroundGradient { get; }
        public string Primary { get; }
        public string Accent { get; }
        public string MessageOddBg { get; }
        public string MessageEvenBg { get; }
        public string TextColor { get; }
        public ChatTheme(string name, string bg, string primary, string accent, string msgOdd, string msgEven, string text)
        {
            Name = name; BackgroundGradient = bg; Primary = primary; Accent = accent; MessageOddBg = msgOdd; MessageEvenBg = msgEven; TextColor = text;
        }
    }

    public static class ThemeRegistry
    {
        private static readonly Dictionary<string, ChatTheme> _themes = new();
        static ThemeRegistry()
        {
            // Light (mặc định gần giống hiện tại)
            Register(new ChatTheme(
                "light",
                "linear-gradient(135deg, #6a11cb 0%, #2575fc 100%)",
                "#6a11cb",
                "#2575fc",
                "rgba(106,17,203,0.05)",
                "#ffffff",
                "#333"));

            // Dark
            Register(new ChatTheme(
                "dark",
                "linear-gradient(135deg,#141E30 0%,#243B55 100%)",
                "#8e44ad",
                "#3498db",
                "#2c3e50",
                "#34495e",
                "#ecf0f1"));

            // Neon (điều chỉnh độ tương phản: nền tối hơn, chữ sáng, bong bóng tối)
            Register(new ChatTheme(
                "neon",
                "linear-gradient(135deg,#0d0221 0%, #3a0ca3 100%)",
                "#ff00ff",
                "#00ffff",
                "#14031a",
                "#001a1a",
                "#eaffff"));

            // Ocean
            Register(new ChatTheme(
                "ocean",
                "linear-gradient(135deg,#001832 0%, #004e92 100%)",
                "#00b7ff",
                "#00ffd1",
                "#03223f",
                "#053055",
                "#e6f7ff"));

            // Forest
            Register(new ChatTheme(
                "forest",
                "linear-gradient(135deg,#0b3d0b 0%, #195d19 100%)",
                "#2ecc71",
                "#a3e635",
                "#0f4d0f",
                "#145a14",
                "#ecfdf5"));

            // Sunset (nền sáng -> chữ tối để đảm bảo tương phản)
            Register(new ChatTheme(
                "sunset",
                "linear-gradient(135deg,#ff9a9e 0%, #fad0c4 100%)",
                "#e67e22",
                "#e84393",
                "rgba(255,255,255,0.8)",
                "rgba(255,255,255,0.9)",
                "#1a1a1a"));

            // High Contrast
            Register(new ChatTheme(
                "high-contrast",
                "linear-gradient(135deg,#000000 0%, #111111 100%)",
                "#ffff00",
                "#00ff00",
                "#0d0d0d",
                "#1a1a1a",
                "#ffffff"));
        }

        public static void Register(ChatTheme theme) => _themes[theme.Name] = theme;
        public static ChatTheme Get(string name) => _themes.ContainsKey(name) ? _themes[name] : _themes["light"];
        public static IEnumerable<ChatTheme> GetAll() => _themes.Values;
    }
}
