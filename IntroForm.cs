using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace TypeCastRPG
{
    public class IntroForm : Form
    {
        private readonly System.Windows.Forms.Timer _timer;
        private float _pulse;
        private float _pulseDir = 1f;
        private bool _started;

        public IntroForm()
        {
            Text = "TypeCast: Arena of Spells";
            WindowState = FormWindowState.Maximized;
            FormBorderStyle = FormBorderStyle.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.Black;
            KeyPreview = true;

            _timer = new System.Windows.Forms.Timer { Interval = 30 };
            _timer.Tick += (s, e) =>
            {
                _pulse += 0.03f * _pulseDir;
                if (_pulse >= 1f) { _pulse = 1f; _pulseDir = -1f; }
                else if (_pulse <= 0f) { _pulse = 0f; _pulseDir = 1f; }
                Invalidate();
            };
            _timer.Start();

            KeyDown += (s, e) => GoToSetup();
            MouseClick += (s, e) => GoToSetup();
        }

        private void GoToSetup()
        {
            if (_started) return;
            _started = true;
            _timer.Stop();
            Hide();
            using var setup = new CharacterSetupForm();
            if (setup.ShowDialog() == DialogResult.OK)
            {
                using var game = new GameForm();
                game.ShowDialog();
            }
            Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            using var bg = new LinearGradientBrush(ClientRectangle, Color.FromArgb(10, 10, 20), Color.FromArgb(35, 20, 55), 90f);
            g.FillRectangle(bg, ClientRectangle);

            float cx = Width / 2f;
            float symCenterY = Height * 0.38f;
            float baseSize = Math.Min(Width, Height) * 0.16f;
            float size = baseSize * (1f + _pulse * 0.12f);
            var bounds = new RectangleF(cx - size / 2f, symCenterY - size / 2f, size, size);

            using var glow = new SolidBrush(Color.FromArgb((int)(60 + _pulse * 60), Color.MediumPurple));
            g.FillEllipse(glow, bounds.X - size * 0.25f, bounds.Y - size * 0.25f, size * 1.5f, size * 1.5f);
            SymbolRenderer.DrawSymbol(g, SymbolType.Star, bounds, Color.Gold);

            using var titleFont = new Font("Segoe UI Black", 42, FontStyle.Bold);
            using var subFont = new Font("Segoe UI", 16, FontStyle.Regular);
            using var promptFont = new Font("Segoe UI", 13, FontStyle.Italic);
            var format = new StringFormat { Alignment = StringAlignment.Center };

            g.DrawString("TYPECAST", titleFont, Brushes.White, new RectangleF(0, Height * 0.55f, Width, 70), format);
            g.DrawString("Arena of Spells", subFont, Brushes.LightGray, new RectangleF(0, Height * 0.65f, Width, 40), format);
            g.DrawString("A Precision Typist RPG", subFont, Brushes.DimGray, new RectangleF(0, Height * 0.70f, Width, 40), format);

            int alpha = Math.Clamp((int)(150 + _pulse * 105), 0, 255);
            using var promptBrush = new SolidBrush(Color.FromArgb(alpha, Color.White));
            g.DrawString("Press ENTER or click anywhere to begin", promptFont, promptBrush, new RectangleF(0, Height * 0.85f, Width, 30), format);
        }
    }
}
