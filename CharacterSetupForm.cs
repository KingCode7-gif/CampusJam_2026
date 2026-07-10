namespace TypeCastRPG
{
    public class CharacterSetupForm : Form
    {
        private readonly TextBox _nameBox;
        private readonly RadioButton _maleRadio;
        private readonly RadioButton _femaleRadio;
        private readonly Panel _preview;
        private readonly Label _errorLabel;

        private Gender _gender = Gender.Male;
        private Color _color = GameData.ColorChoices[0];
        private SymbolType _symbol = SymbolType.Star;

        private readonly List<Button> _colorButtons = new();
        private readonly List<Panel> _symbolPanels = new();

        public CharacterSetupForm()
        {
            Text = "Create Your Spellcaster";
            Size = new Size(760, 620);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(18, 18, 28);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10);

            var title = new Label
            {
                Text = "Forge Your Spellcaster",
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(30, 20),
                ForeColor = Color.Gold
            };
            Controls.Add(title);

            // --- Name ---
            var nameLabel = new Label { Text = "Character Name:", Location = new Point(30, 80), AutoSize = true };
            _nameBox = new TextBox { Location = new Point(30, 105), Width = 260, Font = new Font("Segoe UI", 12) };
            Controls.Add(nameLabel);
            Controls.Add(_nameBox);

            // --- Gender ---
            var genderLabel = new Label { Text = "Gender:", Location = new Point(30, 145), AutoSize = true };
            _maleRadio = new RadioButton { Text = "Male", Location = new Point(30, 170), Checked = true, AutoSize = true };
            _femaleRadio = new RadioButton { Text = "Female", Location = new Point(120, 170), AutoSize = true };
            _maleRadio.CheckedChanged += (s, e) => { if (_maleRadio.Checked) { _gender = Gender.Male; _preview.Invalidate(); } };
            _femaleRadio.CheckedChanged += (s, e) => { if (_femaleRadio.Checked) { _gender = Gender.Female; _preview.Invalidate(); } };
            Controls.Add(genderLabel);
            Controls.Add(_maleRadio);
            Controls.Add(_femaleRadio);

            // --- Color swatches ---
            var colorLabel = new Label { Text = "Robe Color:", Location = new Point(30, 210), AutoSize = true };
            Controls.Add(colorLabel);
            int cx = 30;
            foreach (var c in GameData.ColorChoices)
            {
                var btn = new Button
                {
                    Location = new Point(cx, 235),
                    Size = new Size(34, 34),
                    BackColor = c,
                    FlatStyle = FlatStyle.Flat,
                    Tag = c
                };
                btn.FlatAppearance.BorderSize = 2;
                btn.FlatAppearance.BorderColor = Color.Gray;
                btn.Click += (s, e) =>
                {
                    _color = (Color)((Button)s!).Tag!;
                    HighlightColorSelection();
                    _preview.Invalidate();
                };
                _colorButtons.Add(btn);
                Controls.Add(btn);
                cx += 44;
            }
            HighlightColorSelection();

            // --- Symbol choices ---
            var symLabel = new Label { Text = "Spell Symbol:", Location = new Point(30, 285), AutoSize = true };
            Controls.Add(symLabel);
            var symbols = new[] { SymbolType.Star, SymbolType.Flame, SymbolType.Leaf, SymbolType.Bolt };
            int sx = 30;
            foreach (var sym in symbols)
            {
                var panel = new Panel { Location = new Point(sx, 310), Size = new Size(50, 50), BackColor = Color.FromArgb(35, 35, 50), Tag = sym };
                panel.Paint += (s, e) =>
                {
                    var p = (Panel)s!;
                    SymbolRenderer.DrawSymbol(e.Graphics, (SymbolType)p.Tag!, new RectangleF(8, 8, 34, 34), Color.White);
                    if ((SymbolType)p.Tag! == _symbol)
                        e.Graphics.DrawRectangle(new Pen(Color.Gold, 2), 1, 1, p.Width - 3, p.Height - 3);
                };
                panel.Click += (s, e) =>
                {
                    _symbol = (SymbolType)((Panel)s!).Tag!;
                    foreach (var p in _symbolPanels) p.Invalidate();
                    _preview.Invalidate();
                };
                _symbolPanels.Add(panel);
                Controls.Add(panel);
                sx += 62;
            }

            // --- Preview ---
            var previewLabel = new Label { Text = "Preview:", Location = new Point(440, 80), AutoSize = true };
            Controls.Add(previewLabel);
            _preview = new Panel
            {
                Location = new Point(440, 105),
                Size = new Size(260, 380),
                BackColor = Color.FromArgb(28, 28, 42),
                BorderStyle = BorderStyle.FixedSingle
            };
            _preview.Paint += (s, e) =>
            {
                SymbolRenderer.DrawCharacter(e.Graphics, new Rectangle(20, 10, 220, 300), _gender, _color, _symbol);
                using var f = new Font("Segoe UI", 12, FontStyle.Bold);
                var nm = string.IsNullOrWhiteSpace(_nameBox.Text) ? "Hero" : _nameBox.Text;
                e.Graphics.DrawString(nm, f, Brushes.White, new RectangleF(0, 320, 260, 30),
                    new StringFormat { Alignment = StringAlignment.Center });
            };
            Controls.Add(_preview);
            _nameBox.TextChanged += (s, e) => _preview.Invalidate();

            _errorLabel = new Label
            {
                Location = new Point(30, 500),
                Size = new Size(400, 25),
                ForeColor = Color.OrangeRed,
                Text = ""
            };
            Controls.Add(_errorLabel);

            var startButton = new Button
            {
                Text = "Enter the Arena",
                Location = new Point(30, 530),
                Size = new Size(200, 45),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                BackColor = Color.Goldenrod,
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat
            };
            startButton.Click += StartButton_Click;
            Controls.Add(startButton);

            AcceptButton = startButton;
        }

        private void HighlightColorSelection()
        {
            foreach (var b in _colorButtons)
            {
                bool selected = ((Color)b.Tag!) == _color;
                b.FlatAppearance.BorderColor = selected ? Color.Gold : Color.Gray;
                b.FlatAppearance.BorderSize = selected ? 3 : 1;
            }
        }

        private void StartButton_Click(object? sender, EventArgs e)
        {
            var name = _nameBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                _errorLabel.Text = "Please enter your character's name.";
                return;
            }
            if (name.Length > 18)
            {
                _errorLabel.Text = "Name must be 18 characters or fewer.";
                return;
            }

            GameData.PlayerName = name;
            GameData.PlayerGender = _gender;
            GameData.CharacterColor = _color;
            GameData.ChosenSymbol = _symbol;

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
