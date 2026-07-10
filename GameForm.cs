using System.Drawing.Drawing2D;

namespace TypeCastRPG
{
    public enum GameState { Normal, BossFight, GameOver }

    public class Effect
    {
        public float X, Y;
        public float Timer;
        public float MaxTimer;
        public Color Color;
    }

    public class GameForm : Form
    {
        private readonly System.Windows.Forms.Timer _tick;
        private readonly Random _rng = new();

        private readonly List<Enemy> _enemies = new();
        private readonly List<Effect> _effects = new();

        private string _typedBuffer = "";
        private GameState _state = GameState.Normal;

        private int _score;
        private int _level = 1;
        private int _lives = 3;
        private int _wavekills;
        private const int KillsPerLevel = 8;
        private const int BossEveryLevels = 4;
        private int _bossesDefeated;

        private double _spawnAccumulatorMs;
        private double _wrongFlashMs;

        // Boss state
        private Enemy? _boss;
        private double _bossTimeRemainingMs;
        private double _bossTimeLimitMs;

        public GameForm()
        {
            Text = "TypeCast: Arena of Spells";
            WindowState = FormWindowState.Maximized;
            FormBorderStyle = FormBorderStyle.None;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            KeyPreview = true;
            BackColor = Color.Black;

            KeyDown += GameForm_KeyDown;
            KeyPress += GameForm_KeyPress;

            _tick = new System.Windows.Forms.Timer { Interval = 30 };
            _tick.Tick += Tick_Tick;
            _tick.Start();
        }

        // ---------------------------------------------------------------
        // Main loop
        // ---------------------------------------------------------------
        private void Tick_Tick(object? sender, EventArgs e)
        {
            if (_state == GameState.GameOver)
            {
                Invalidate();
                return;
            }

            if (_wrongFlashMs > 0) _wrongFlashMs -= _tick.Interval;

            if (_state == GameState.Normal)
            {
                UpdateSpawning();
                UpdateEnemies();
            }
            else if (_state == GameState.BossFight)
            {
                UpdateBoss();
            }

            UpdateEffects();
            Invalidate();
        }

        private int GroundY => ClientSize.Height - 90;

        private void UpdateSpawning()
        {
            double interval = Math.Max(1400 - _level * 70, 450);
            _spawnAccumulatorMs += _tick.Interval;
            if (_spawnAccumulatorMs >= interval)
            {
                _spawnAccumulatorMs = 0;
                SpawnEnemy();
            }
        }

        private void SpawnEnemy()
        {
            var words = WordBank.TierFor(_level);
            string word = words[_rng.Next(words.Length)];
            float x = _rng.Next(80, Math.Max(120, ClientSize.Width - 80));
            float speed = 0.6f + _level * 0.09f;

            _enemies.Add(new Enemy
            {
                Word = word,
                X = x,
                Y = -40,
                Speed = speed,
                BodyColor = Color.FromArgb(255, _rng.Next(120, 220), _rng.Next(40, 100), _rng.Next(40, 140)),
                Size = 34 + Math.Min(word.Length, 10)
            });
        }

        private void UpdateEnemies()
        {
            for (int i = _enemies.Count - 1; i >= 0; i--)
            {
                var en = _enemies[i];
                en.Y += en.Speed * (_tick.Interval / 16.0f);
                if (en.Y >= GroundY)
                {
                    _enemies.RemoveAt(i);
                    _lives--;
                    ResetBufferIfInvalid();
                    if (_lives <= 0)
                    {
                        _state = GameState.GameOver;
                        return;
                    }
                }
            }
        }

        private void UpdateBoss()
        {
            if (_boss == null) return;
            _bossTimeRemainingMs -= _tick.Interval;
            if (_bossTimeRemainingMs <= 0)
            {
                _lives--;
                if (_lives <= 0)
                {
                    _state = GameState.GameOver;
                    return;
                }
                // retry the same boss with a fresh timer
                _typedBuffer = "";
                _bossTimeRemainingMs = _bossTimeLimitMs;
            }
        }

        private void UpdateEffects()
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                _effects[i].Timer -= _tick.Interval;
                if (_effects[i].Timer <= 0) _effects.RemoveAt(i);
            }
        }

        // ---------------------------------------------------------------
        // Input
        // ---------------------------------------------------------------
        private void GameForm_KeyDown(object? sender, KeyEventArgs e)
        {
            if (_state == GameState.GameOver)
            {
                if (e.KeyCode == Keys.Enter) RestartGame();
                else if (e.KeyCode == Keys.Escape) Close();
                return;
            }

            if (e.KeyCode == Keys.Escape) Close();

            if (e.KeyCode == Keys.Back && _typedBuffer.Length > 0)
            {
                _typedBuffer = _typedBuffer[..^1];
            }
        }

        private void GameForm_KeyPress(object? sender, KeyPressEventArgs e)
        {
            if (_state == GameState.GameOver) return;
            char c = char.ToLowerInvariant(e.KeyChar);
            if (!char.IsLetter(c) && c != ' ') return;

            string tentative = _typedBuffer + c;

            if (_state == GameState.BossFight && _boss != null)
            {
                if (_boss.Word.StartsWith(tentative, StringComparison.OrdinalIgnoreCase))
                {
                    _typedBuffer = tentative;
                    if (string.Equals(_typedBuffer, _boss.Word, StringComparison.OrdinalIgnoreCase))
                        DefeatBoss();
                }
                else
                {
                    _wrongFlashMs = 150;
                }
                return;
            }

            // Normal state: does any active enemy word start with the tentative buffer?
            bool anyMatch = _enemies.Any(en => en.Word.StartsWith(tentative, StringComparison.OrdinalIgnoreCase));
            if (anyMatch)
            {
                _typedBuffer = tentative;
                var killed = _enemies.FirstOrDefault(en => string.Equals(en.Word, _typedBuffer, StringComparison.OrdinalIgnoreCase));
                if (killed != null) DestroyEnemy(killed);
            }
            else
            {
                _wrongFlashMs = 150;
            }
        }

        private void ResetBufferIfInvalid()
        {
            if (_typedBuffer.Length == 0) return;
            bool stillValid = _enemies.Any(en => en.Word.StartsWith(_typedBuffer, StringComparison.OrdinalIgnoreCase));
            if (!stillValid) _typedBuffer = "";
        }

        // ---------------------------------------------------------------
        // Game events
        // ---------------------------------------------------------------
        private void DestroyEnemy(Enemy en)
        {
            _enemies.Remove(en);
            _score += en.Word.Length * 10;
            _wavekills++;
            _typedBuffer = "";
            _effects.Add(new Effect { X = en.X, Y = en.Y, Timer = 300, MaxTimer = 300, Color = en.BodyColor });

            if (_wavekills >= KillsPerLevel)
            {
                _wavekills = 0;
                _level++;
                if (_level % BossEveryLevels == 0)
                {
                    StartBossFight();
                }
            }
        }

        private void StartBossFight()
        {
            _enemies.Clear();
            _typedBuffer = "";
            _state = GameState.BossFight;

            var sentences = WordBank.BossSentences;
            int idx = Math.Min(_bossesDefeated, sentences.Length - 1);
            string sentence = sentences[idx];

            _boss = new Enemy
            {
                Word = sentence,
                X = ClientSize.Width / 2f,
                Y = 140,
                Speed = 0,
                BodyColor = Color.FromArgb(255, 200, 30, 30),
                Size = 90
            };

            _bossTimeLimitMs = Math.Max(11000 - _bossesDefeated * 500, 6000);
            _bossTimeRemainingMs = _bossTimeLimitMs;
        }

        private void DefeatBoss()
        {
            _score += 500 + _bossesDefeated * 100;
            _bossesDefeated++;
            _boss = null;
            _typedBuffer = "";
            _state = GameState.Normal;
            _spawnAccumulatorMs = 0;
        }

        private void RestartGame()
        {
            _enemies.Clear();
            _effects.Clear();
            _typedBuffer = "";
            _score = 0;
            _level = 1;
            _lives = 3;
            _wavekills = 0;
            _bossesDefeated = 0;
            _boss = null;
            _spawnAccumulatorMs = 0;
            _state = GameState.Normal;
        }

        // ---------------------------------------------------------------
        // Rendering
        // ---------------------------------------------------------------
        private Arena CurrentArena => Arena.All[_bossesDefeated % Arena.All.Length];

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var arena = CurrentArena;

            using var sky = new LinearGradientBrush(ClientRectangle, arena.SkyTop, arena.SkyBottom, 90f);
            g.FillRectangle(sky, ClientRectangle);
            using var ground = new SolidBrush(arena.Ground);
            g.FillRectangle(ground, 0, GroundY + 20, ClientSize.Width, ClientSize.Height - GroundY - 20);

            DrawHud(g, arena);

            if (_wrongFlashMs > 0)
            {
                using var flash = new SolidBrush(Color.FromArgb((int)(90 * (_wrongFlashMs / 150.0)), Color.Red));
                g.FillRectangle(flash, ClientRectangle);
            }

            foreach (var en in _enemies) DrawEnemy(g, en);
            foreach (var fx in _effects) DrawEffect(g, fx);

            if (_state == GameState.BossFight && _boss != null) DrawBoss(g, _boss);

            DrawPlayer(g);
            DrawTypedBuffer(g);

            if (_state == GameState.GameOver) DrawGameOver(g);
        }

        private void DrawHud(Graphics g, Arena arena)
        {
            using var font = new Font("Segoe UI", 13, FontStyle.Bold);
            using var smallFont = new Font("Segoe UI", 11);
            g.DrawString($"{GameData.PlayerName}", font, Brushes.White, 20, 15);
            g.DrawString($"Score: {_score}", smallFont, Brushes.White, 20, 42);
            g.DrawString($"Level: {_level}", smallFont, Brushes.White, 20, 64);
            g.DrawString(arena.Name, smallFont, Brushes.LightGoldenrodYellow, ClientSize.Width - 220, 15);

            // Lives as hearts
            for (int i = 0; i < 3; i++)
            {
                var color = i < _lives ? Color.Crimson : Color.FromArgb(90, 90, 90);
                using var b = new SolidBrush(color);
                g.FillEllipse(b, ClientSize.Width - 200 + i * 34, 45, 20, 20);
            }

            if (_state == GameState.BossFight)
            {
                float pct = (float)(_bossTimeRemainingMs / _bossTimeLimitMs);
                var barRect = new RectangleF(ClientSize.Width / 2f - 200, 90, 400, 18);
                using var back = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
                g.FillRectangle(back, barRect);
                using var fill = new SolidBrush(pct > 0.3f ? Color.LimeGreen : Color.OrangeRed);
                g.FillRectangle(fill, barRect.X, barRect.Y, barRect.Width * Math.Max(pct, 0), barRect.Height);
                g.DrawRectangle(Pens.White, barRect.X, barRect.Y, barRect.Width, barRect.Height);
            }
        }

        private void DrawEnemy(Graphics g, Enemy en)
        {
            using var body = new SolidBrush(en.BodyColor);
            g.FillEllipse(body, en.X - en.Size / 2, en.Y - en.Size / 2, en.Size, en.Size);
            g.DrawEllipse(Pens.Black, en.X - en.Size / 2, en.Y - en.Size / 2, en.Size, en.Size);

            using var font = new Font("Consolas", 12, FontStyle.Bold);
            bool isTarget = _typedBuffer.Length > 0 && en.Word.StartsWith(_typedBuffer, StringComparison.OrdinalIgnoreCase);
            int matchLen = isTarget ? _typedBuffer.Length : 0;

            var rect = new RectangleF(en.X - 60, en.Y - en.Size / 2 - 26, 120, 20);
            using var bgBrush = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
            g.FillRectangle(bgBrush, rect);

            // typed portion highlighted gold, rest white
            string typedPart = en.Word[..matchLen];
            string restPart = en.Word[matchLen..];
            float totalWidth = g.MeasureString(en.Word, font).Width;
            float startX = en.X - totalWidth / 2f;
            g.DrawString(typedPart, font, Brushes.Gold, startX, rect.Y + 1);
            float typedWidth = g.MeasureString(typedPart, font).Width;
            g.DrawString(restPart, font, Brushes.White, startX + typedWidth, rect.Y + 1);
        }

        private void DrawBoss(Graphics g, Enemy boss)
        {
            using var body = new SolidBrush(boss.BodyColor);
            g.FillEllipse(body, boss.X - boss.Size / 2, boss.Y - boss.Size / 2, boss.Size, boss.Size);
            g.DrawEllipse(new Pen(Color.Black, 2), boss.X - boss.Size / 2, boss.Y - boss.Size / 2, boss.Size, boss.Size);

            using var font = new Font("Consolas", 16, FontStyle.Bold);
            int matchLen = _typedBuffer.Length;
            string typedPart = boss.Word[..Math.Min(matchLen, boss.Word.Length)];
            string restPart = boss.Word[typedPart.Length..];
            float totalWidth = g.MeasureString(boss.Word, font).Width;
            float startX = boss.X - totalWidth / 2f;
            float y = boss.Y + boss.Size / 2 + 20;

            using var bgBrush = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            g.FillRectangle(bgBrush, startX - 10, y - 4, totalWidth + 20, 30);
            g.DrawString(typedPart, font, Brushes.Gold, startX, y);
            float typedWidth = g.MeasureString(typedPart, font).Width;
            g.DrawString(restPart, font, Brushes.White, startX + typedWidth, y);
        }

        private void DrawEffect(Graphics g, Effect fx)
        {
            float pct = fx.Timer / fx.MaxTimer;
            float size = 60 * (1 - pct) + 20;
            int alpha = (int)(255 * pct);
            using var pen = new Pen(Color.FromArgb(alpha, fx.Color), 3);
            g.DrawEllipse(pen, fx.X - size / 2, fx.Y - size / 2, size, size);
        }

        private void DrawPlayer(Graphics g)
        {
            var area = new Rectangle(ClientSize.Width / 2 - 60, GroundY - 130, 120, 150);
            SymbolRenderer.DrawCharacter(g, area, GameData.PlayerGender, GameData.CharacterColor, GameData.ChosenSymbol);
        }

        private void DrawTypedBuffer(Graphics g)
        {
            using var font = new Font("Consolas", 18, FontStyle.Bold);
            var format = new StringFormat { Alignment = StringAlignment.Center };
            string display = _typedBuffer.Length == 0 ? "_" : _typedBuffer;
            g.DrawString(display, font, Brushes.Cyan, new RectangleF(0, GroundY + 30, ClientSize.Width, 30), format);
        }

        private void DrawGameOver(Graphics g)
        {
            using var overlay = new SolidBrush(Color.FromArgb(190, 0, 0, 0));
            g.FillRectangle(overlay, ClientRectangle);

            using var titleFont = new Font("Segoe UI Black", 40, FontStyle.Bold);
            using var infoFont = new Font("Segoe UI", 16);

            // Use a StringFormat that centers text vertically as well as
            // horizontally. Increase the rectangle heights to ensure the
            // large title and bold font are not clipped on some displays.
            var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            // Larger title rectangle to avoid clipping of heavy fonts.
            var titleRect = new RectangleF(0, ClientSize.Height * 0.30f, ClientSize.Width, 120);
            g.DrawString("YOUR SPELLS HAVE FADED", titleFont, Brushes.OrangeRed, titleRect, format);

            // Info lines with slightly increased height to ensure full rendering.
            var infoRect1 = new RectangleF(0, ClientSize.Height * 0.48f, ClientSize.Width, 40);
            g.DrawString($"Final Score: {_score}    |    Level Reached: {_level}    |    Bosses Defeated: {_bossesDefeated}",
                infoFont, Brushes.White, infoRect1, format);

            var infoRect2 = new RectangleF(0, ClientSize.Height * 0.56f, ClientSize.Width, 36);
            g.DrawString("Press ENTER to try again, or ESC to quit", infoFont, Brushes.LightGray, infoRect2, format);
        }
    }
}
