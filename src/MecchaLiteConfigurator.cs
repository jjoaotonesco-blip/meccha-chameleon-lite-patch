using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("MECCHA CHAMELEON Lite Configurator")]
[assembly: System.Reflection.AssemblyDescription("Reversible configuration-only performance patch")]
[assembly: System.Reflection.AssemblyCompany("Community project")]
[assembly: System.Reflection.AssemblyProduct("MECCHA CHAMELEON Lite Configurator")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]

namespace MecchaLite
{
    internal sealed class FileState
    {
        public string Path { get; set; }
        public bool Existed { get; set; }
        public string BackupName { get; set; }
        public string OriginalSha256 { get; set; }
    }

    internal sealed class PatchState
    {
        public string PatchVersion { get; set; }
        public string AppliedAt { get; set; }
        public string BackupDirectory { get; set; }
        public List<FileState> Files { get; set; }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(18, 22, 28);
        private static readonly Color Card = Color.FromArgb(29, 35, 43);
        private static readonly Color Card2 = Color.FromArgb(36, 43, 52);
        private static readonly Color TextMain = Color.FromArgb(239, 244, 248);
        private static readonly Color TextMuted = Color.FromArgb(158, 169, 181);
        private static readonly Color Accent = Color.FromArgb(41, 204, 157);
        private static readonly Color AccentDark = Color.FromArgb(28, 151, 116);
        private static readonly Color Danger = Color.FromArgb(224, 83, 94);

        private readonly string configDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Chameleon", "Saved", "Config", "Windows");
        private readonly string patchDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Chameleon", "MecchaLitePatch");

        private NumericUpDown renderScale;
        private NumericUpDown mipBias;
        private NumericUpDown poolSize;
        private NumericUpDown viewDistance;
        private ComboBox anisotropy;
        private CheckBox disableAA;
        private CheckBox disableShadows;
        private CheckBox disableBloom;
        private CheckBox disableMotionBlur;
        private CheckBox disableAO;
        private CheckBox disableReflections;
        private CheckBox disableGI;
        private CheckBox disableDepthOfField;
        private CheckBox disableVolumetricFog;
        private Label statusLabel;
        private Label summaryLabel;

        private string GameUserSettingsPath { get { return Path.Combine(configDir, "GameUserSettings.ini"); } }
        private string EngineIniPath { get { return Path.Combine(configDir, "Engine.ini"); } }
        private string StatePath { get { return Path.Combine(patchDataDir, "current.json"); } }
        private string BackupRoot { get { return Path.Combine(patchDataDir, "Backups"); } }

        public MainForm()
        {
            Text = "MECCHA CHAMELEON Lite Configurator";
            ClientSize = new Size(900, 690);
            MinimumSize = new Size(900, 690);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Bg;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            BuildUi();
            SetPresetLite();
            LoadCurrentConfiguration();
            UpdateStatus();
        }

        private void BuildUi()
        {
            Panel header = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = Color.FromArgb(22, 28, 35) };
            Controls.Add(header);

            Label title = new Label
            {
                Text = "MECCHA CHAMELEON  /  LITE CONFIGURATOR",
                Font = new Font("Segoe UI Semibold", 18f, FontStyle.Bold),
                ForeColor = TextMain,
                AutoSize = true,
                Location = new Point(28, 20)
            };
            header.Controls.Add(title);

            Label subtitle = new Label
            {
                Text = "Configuração gráfica reversível • Unreal Engine 5.6 • sem alterar ficheiros do jogo",
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(31, 61)
            };
            header.Controls.Add(subtitle);

            statusLabel = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
                Location = new Point(700, 30),
                Size = new Size(165, 36),
                BackColor = Card2,
                ForeColor = TextMuted
            };
            header.Controls.Add(statusLabel);

            Panel left = CreateCard(new Point(24, 124), new Size(410, 420));
            Controls.Add(left);
            AddSectionTitle(left, "DESEMPENHO", "Resolução interna, texturas e distância", 20);

            AddNumberRow(left, "Escala de renderização", "%", 88, 40, 100, 1, 0, out renderScale);
            AddNumberRow(left, "Texturas — mip bias", "níveis", 146, 0, 4, 0.5m, 1, out mipBias);
            AddNumberRow(left, "Limite de VRAM/texturas", "MB", 204, 64, 2048, 64, 0, out poolSize);
            AddNumberRow(left, "Distância de visão", "%", 262, 30, 100, 5, 0, out viewDistance);

            Label anisoLabel = MakeLabel("Filtro anisotrópico", new Point(22, 324), TextMain, 10f);
            left.Controls.Add(anisoLabel);
            anisotropy = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                BackColor = Card2,
                ForeColor = TextMain,
                Location = new Point(240, 319),
                Size = new Size(142, 31)
            };
            anisotropy.Items.AddRange(new object[] { "Off (0)", "2x", "4x", "8x", "16x" });
            anisotropy.SelectedIndex = 0;
            left.Controls.Add(anisotropy);

            summaryLabel = new Label
            {
                Text = "",
                ForeColor = Accent,
                AutoSize = false,
                Location = new Point(22, 370),
                Size = new Size(360, 30),
                TextAlign = ContentAlignment.MiddleLeft
            };
            left.Controls.Add(summaryLabel);
            renderScale.ValueChanged += delegate { UpdateSummary(); };

            Panel right = CreateCard(new Point(454, 124), new Size(422, 420));
            Controls.Add(right);
            AddSectionTitle(right, "EFEITOS VISUAIS", "Marca o que deve ficar desligado", 20);

            disableAA = AddToggle(right, "Anti-aliasing", 82);
            disableShadows = AddToggle(right, "Sombras", 119);
            disableBloom = AddToggle(right, "Bloom e lens flare", 156);
            disableMotionBlur = AddToggle(right, "Motion blur", 193);
            disableAO = AddToggle(right, "Ambient occlusion / SSAO", 230);
            disableReflections = AddToggle(right, "Reflexos / SSR / Lumen", 267);
            disableGI = AddToggle(right, "Iluminação global Lumen", 304);
            disableDepthOfField = AddToggle(right, "Depth of field", 341);
            disableVolumetricFog = AddToggle(right, "Volumetric fog", 378);

            Panel presets = new Panel { Location = new Point(24, 560), Size = new Size(852, 46), BackColor = Bg };
            Controls.Add(presets);
            Button ultra = MakeButton("ULTRA LITE", new Point(0, 0), new Size(126, 42), Card2, TextMain);
            Button lite = MakeButton("LITE", new Point(136, 0), new Size(110, 42), AccentDark, Color.White);
            Button balanced = MakeButton("BALANCED", new Point(256, 0), new Size(126, 42), Card2, TextMain);
            ultra.Click += delegate { SetPresetUltra(); };
            lite.Click += delegate { SetPresetLite(); };
            balanced.Click += delegate { SetPresetBalanced(); };
            presets.Controls.Add(ultra);
            presets.Controls.Add(lite);
            presets.Controls.Add(balanced);

            Button openFolder = MakeButton("ABRIR CONFIG", new Point(390, 0), new Size(134, 42), Card2, TextMain);
            openFolder.Click += delegate { OpenConfigFolder(); };
            presets.Controls.Add(openFolder);

            Button restore = MakeButton("RESTAURAR", new Point(534, 0), new Size(132, 42), Danger, Color.White);
            restore.Click += delegate { RestoreOriginals(); };
            presets.Controls.Add(restore);

            Button apply = MakeButton("APLICAR", new Point(676, 0), new Size(176, 42), Accent, Color.FromArgb(12, 43, 34));
            apply.Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold);
            apply.Click += delegate { ApplyConfiguration(); };
            presets.Controls.Add(apply);

            Label footer = new Label
            {
                Text = "Backup automático antes da primeira alteração  •  Fecha o jogo antes de aplicar/restaurar",
                ForeColor = TextMuted,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(24, 622),
                Size = new Size(852, 32)
            };
            Controls.Add(footer);
        }

        private Panel CreateCard(Point location, Size size)
        {
            return new Panel { Location = location, Size = size, BackColor = Card };
        }

        private void AddSectionTitle(Panel panel, string title, string subtitle, int y)
        {
            panel.Controls.Add(MakeLabel(title, new Point(22, y), Accent, 11f, FontStyle.Bold));
            panel.Controls.Add(MakeLabel(subtitle, new Point(22, y + 29), TextMuted, 9f));
        }

        private Label MakeLabel(string text, Point location, Color color, float size, FontStyle style)
        {
            return new Label
            {
                Text = text,
                Location = location,
                ForeColor = color,
                Font = new Font("Segoe UI", size, style),
                AutoSize = true
            };
        }

        private Label MakeLabel(string text, Point location, Color color, float size)
        {
            return MakeLabel(text, location, color, size, FontStyle.Regular);
        }

        private void AddNumberRow(Panel panel, string label, string suffix, int y, decimal min,
            decimal max, decimal increment, int decimalPlaces, out NumericUpDown control)
        {
            panel.Controls.Add(MakeLabel(label, new Point(22, y + 6), TextMain, 10f));
            control = new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Increment = increment,
                DecimalPlaces = decimalPlaces,
                BackColor = Card2,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = HorizontalAlignment.Right,
                Location = new Point(240, y),
                Size = new Size(96, 30)
            };
            panel.Controls.Add(control);
            panel.Controls.Add(MakeLabel(suffix, new Point(343, y + 6), TextMuted, 9f));
        }

        private CheckBox AddToggle(Panel panel, string text, int y)
        {
            CheckBox box = new CheckBox
            {
                Text = text,
                Checked = true,
                AutoSize = false,
                Location = new Point(24, y),
                Size = new Size(365, 28),
                FlatStyle = FlatStyle.Flat,
                ForeColor = TextMain,
                BackColor = Card
            };
            panel.Controls.Add(box);
            return box;
        }

        private Button MakeButton(string text, Point location, Size size, Color back, Color fore)
        {
            Button button = new Button
            {
                Text = text,
                Location = location,
                Size = size,
                BackColor = back,
                ForeColor = fore,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private void SetPresetUltra()
        {
            renderScale.Value = 50;
            mipBias.Value = 3.5m;
            poolSize.Value = 128;
            viewDistance.Value = 50;
            anisotropy.SelectedIndex = 0;
            SetAllEffects(true);
            UpdateSummary();
        }

        private void SetPresetLite()
        {
            renderScale.Value = 67;
            mipBias.Value = 2.5m;
            poolSize.Value = 200;
            viewDistance.Value = 70;
            anisotropy.SelectedIndex = 0;
            SetAllEffects(true);
            UpdateSummary();
        }

        private void SetPresetBalanced()
        {
            renderScale.Value = 80;
            mipBias.Value = 1.0m;
            poolSize.Value = 512;
            viewDistance.Value = 85;
            anisotropy.SelectedIndex = 1;
            SetAllEffects(false);
            disableShadows.Checked = true;
            disableMotionBlur.Checked = true;
            disableDepthOfField.Checked = true;
            disableVolumetricFog.Checked = true;
            UpdateSummary();
        }

        private void SetAllEffects(bool disabled)
        {
            disableAA.Checked = disabled;
            disableShadows.Checked = disabled;
            disableBloom.Checked = disabled;
            disableMotionBlur.Checked = disabled;
            disableAO.Checked = disabled;
            disableReflections.Checked = disabled;
            disableGI.Checked = disabled;
            disableDepthOfField.Checked = disabled;
            disableVolumetricFog.Checked = disabled;
        }

        private void UpdateSummary()
        {
            double linear = (double)renderScale.Value / 100.0;
            int reduction = (int)Math.Round((1.0 - linear * linear) * 100.0);
            summaryLabel.Text = "≈ " + reduction.ToString(CultureInfo.InvariantCulture) + "% menos píxeis processados";
        }

        private void LoadCurrentConfiguration()
        {
            try
            {
                if (!File.Exists(EngineIniPath))
                {
                    UpdateSummary();
                    return;
                }
                string text = File.ReadAllText(EngineIniPath);
                SetDecimalFromIni(renderScale, text, "r.ScreenPercentage");
                SetDecimalFromIni(mipBias, text, "r.Streaming.MipBias");
                SetDecimalFromIni(poolSize, text, "r.Streaming.PoolSize");

                decimal scale;
                if (TryGetDecimal(text, "r.ViewDistanceScale", out scale))
                    SetNumericSafe(viewDistance, scale * 100m);

                int aniso = GetInt(text, "r.MaxAnisotropy", 0);
                int[] anisoValues = { 0, 2, 4, 8, 16 };
                int index = Array.IndexOf(anisoValues, aniso);
                anisotropy.SelectedIndex = index < 0 ? 0 : index;

                disableAA.Checked = GetInt(text, "r.PostProcessAAQuality", 0) == 0;
                disableShadows.Checked = GetInt(text, "r.ShadowQuality", 0) == 0;
                disableBloom.Checked = GetInt(text, "r.BloomQuality", 0) == 0;
                disableMotionBlur.Checked = GetInt(text, "r.MotionBlurQuality", 0) == 0;
                disableAO.Checked = GetInt(text, "r.AmbientOcclusionLevels", 0) == 0;
                disableReflections.Checked = GetInt(text, "r.ReflectionEnvironment", 0) == 0;
                disableGI.Checked = GetInt(text, "r.Lumen.DiffuseIndirect.Allow", 0) == 0;
                disableDepthOfField.Checked = GetInt(text, "r.DepthOfFieldQuality", 0) == 0;
                disableVolumetricFog.Checked = GetInt(text, "r.VolumetricFog", 0) == 0;
                UpdateSummary();
            }
            catch
            {
                SetPresetLite();
            }
        }

        private void ApplyConfiguration()
        {
            try
            {
                EnsureGameClosed();
                if (!File.Exists(GameUserSettingsPath))
                    throw new InvalidOperationException("GameUserSettings.ini não encontrado. Abre e fecha o jogo uma vez.");

                PatchState state = LoadState();
                if (state == null)
                    state = CreateBackup();

                int aa = disableAA.Checked ? 0 : 2;
                int shadow = disableShadows.Checked ? 0 : 2;
                int gi = disableGI.Checked ? 0 : 2;
                int reflection = disableReflections.Checked ? 0 : 2;
                int post = (disableBloom.Checked && disableMotionBlur.Checked && disableAO.Checked &&
                            disableDepthOfField.Checked) ? 0 : 2;
                int textureQuality = mipBias.Value >= 2.5m ? 0 : (mipBias.Value >= 1m ? 1 : 2);
                int effects = (disableVolumetricFog.Checked && disableDepthOfField.Checked) ? 0 : 1;
                int viewQuality = viewDistance.Value <= 50 ? 0 : (viewDistance.Value <= 75 ? 1 :
                                  (viewDistance.Value <= 90 ? 2 : 3));

                List<KeyValuePair<string, string>> scalability = Pairs(
                    "sg.ResolutionQuality", F(renderScale.Value),
                    "sg.ViewDistanceQuality", viewQuality.ToString(),
                    "sg.AntiAliasingQuality", aa.ToString(),
                    "sg.ShadowQuality", shadow.ToString(),
                    "sg.GlobalIlluminationQuality", gi.ToString(),
                    "sg.ReflectionQuality", reflection.ToString(),
                    "sg.PostProcessQuality", post.ToString(),
                    "sg.TextureQuality", textureQuality.ToString(),
                    "sg.EffectsQuality", effects.ToString(),
                    "sg.FoliageQuality", viewQuality == 0 ? "0" : "1",
                    "sg.ShadingQuality", "0",
                    "sg.LandscapeQuality", viewQuality == 0 ? "0" : "1"
                );

                string gameSettings = File.ReadAllText(GameUserSettingsPath);
                gameSettings = SetIniSection(gameSettings, "ScalabilityGroups", scalability);
                gameSettings = SetIniSection(gameSettings, "/Script/Engine.GameUserSettings",
                    Pairs("bUseDynamicResolution", "False"));
                WriteAtomic(GameUserSettingsPath, gameSettings);

                int[] anisoValues = { 0, 2, 4, 8, 16 };
                int aniso = anisoValues[Math.Max(0, anisotropy.SelectedIndex)];
                List<KeyValuePair<string, string>> system = Pairs(
                    "r.ScreenPercentage", F(renderScale.Value),
                    "r.DynamicRes.OperationMode", "0",
                    "r.TextureStreaming", "1",
                    "r.Streaming.MipBias", F(mipBias.Value),
                    "r.Streaming.PoolSize", F(poolSize.Value),
                    "r.MaxAnisotropy", aniso.ToString(),
                    "r.AntiAliasingMethod", disableAA.Checked ? "0" : "2",
                    "r.PostProcessAAQuality", disableAA.Checked ? "0" : "2",
                    "r.MSAACount", "1",
                    "r.ShadowQuality", disableShadows.Checked ? "0" : "2",
                    "r.Shadow.MaxResolution", disableShadows.Checked ? "64" : "1024",
                    "r.Shadow.CSM.MaxCascades", disableShadows.Checked ? "1" : "2",
                    "r.ContactShadows", disableShadows.Checked ? "0" : "1",
                    "r.DistanceFieldShadowing", disableShadows.Checked ? "0" : "1",
                    "r.BloomQuality", disableBloom.Checked ? "0" : "3",
                    "r.DefaultFeature.Bloom", disableBloom.Checked ? "0" : "1",
                    "r.LensFlareQuality", disableBloom.Checked ? "0" : "1",
                    "r.MotionBlurQuality", disableMotionBlur.Checked ? "0" : "3",
                    "r.DefaultFeature.MotionBlur", disableMotionBlur.Checked ? "0" : "1",
                    "r.MotionBlur.Amount", disableMotionBlur.Checked ? "0" : "0.5",
                    "r.AmbientOcclusionLevels", disableAO.Checked ? "0" : "2",
                    "r.AmbientOcclusion.Method", disableAO.Checked ? "0" : "1",
                    "r.GTAO.Quality", disableAO.Checked ? "0" : "2",
                    "r.DefaultFeature.AmbientOcclusion", disableAO.Checked ? "0" : "1",
                    "r.SSR", disableReflections.Checked ? "0" : "1",
                    "r.SSR.Quality", disableReflections.Checked ? "0" : "2",
                    "r.ReflectionEnvironment", disableReflections.Checked ? "0" : "1",
                    "r.Lumen.Reflections.Allow", disableReflections.Checked ? "0" : "1",
                    "r.Lumen.DiffuseIndirect.Allow", disableGI.Checked ? "0" : "1",
                    "r.DepthOfFieldQuality", disableDepthOfField.Checked ? "0" : "2",
                    "r.LightShaftQuality", disableBloom.Checked ? "0" : "1",
                    "r.VolumetricFog", disableVolumetricFog.Checked ? "0" : "1",
                    "r.MaterialQualityLevel", textureQuality == 0 ? "0" : "1",
                    "r.DetailMode", effects == 0 ? "0" : "1",
                    "r.ViewDistanceScale", F(viewDistance.Value / 100m)
                );
                string engine = File.Exists(EngineIniPath) ? File.ReadAllText(EngineIniPath) : "";
                engine = SetIniSection(engine, "SystemSettings", system);
                WriteAtomic(EngineIniPath, engine);

                UpdateStatus();
                MessageBox.Show(this,
                    "Configuração aplicada.\n\nBackup original: " + state.BackupDirectory,
                    "MECCHA Lite", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Não foi possível aplicar",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RestoreOriginals()
        {
            try
            {
                EnsureGameClosed();
                PatchState state = LoadState();
                if (state == null)
                {
                    MessageBox.Show(this, "Não existe um backup ativo para restaurar.",
                        "MECCHA Lite", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult confirm = MessageBox.Show(this,
                    "Restaurar exatamente os ficheiros existentes antes do patch?",
                    "Restaurar original", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirm != DialogResult.Yes) return;

                foreach (FileState file in state.Files)
                {
                    if (file.Existed)
                    {
                        string source = Path.Combine(state.BackupDirectory, file.BackupName);
                        if (!File.Exists(source))
                            throw new FileNotFoundException("Backup em falta: " + source);
                        Directory.CreateDirectory(Path.GetDirectoryName(file.Path));
                        File.Copy(source, file.Path, true);
                    }
                    else if (File.Exists(file.Path))
                    {
                        File.Delete(file.Path);
                    }
                }
                File.Delete(StatePath);
                SetPresetLite();
                LoadCurrentConfiguration();
                UpdateStatus();
                MessageBox.Show(this, "Ficheiros originais restaurados.", "MECCHA Lite",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Não foi possível restaurar",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenConfigFolder()
        {
            try
            {
                Directory.CreateDirectory(configDir);
                Process.Start("explorer.exe", configDir);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateStatus()
        {
            if (File.Exists(StatePath))
            {
                statusLabel.Text = "●  LITE APLICADO";
                statusLabel.ForeColor = Accent;
            }
            else
            {
                statusLabel.Text = "○  ORIGINAL";
                statusLabel.ForeColor = TextMuted;
            }
        }

        private void EnsureGameClosed()
        {
            string[] names = { "PenguinHotel", "PenguinHotel-Win64-Shipping" };
            foreach (string name in names)
            {
                if (Process.GetProcessesByName(name).Length > 0)
                    throw new InvalidOperationException("O jogo está aberto. Fecha o MECCHA CHAMELEON primeiro.");
            }
        }

        private PatchState CreateBackup()
        {
            Directory.CreateDirectory(BackupRoot);
            string backupDir = Path.Combine(BackupRoot, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
            Directory.CreateDirectory(backupDir);
            List<FileState> files = new List<FileState>();
            foreach (string path in new[] { GameUserSettingsPath, EngineIniPath })
            {
                bool exists = File.Exists(path);
                string name = Path.GetFileName(path);
                FileState item = new FileState
                {
                    Path = path,
                    Existed = exists,
                    BackupName = name,
                    OriginalSha256 = exists ? Sha256(path) : null
                };
                if (exists) File.Copy(path, Path.Combine(backupDir, name), true);
                files.Add(item);
            }
            PatchState state = new PatchState
            {
                PatchVersion = "1.1-gui",
                AppliedAt = DateTime.Now.ToString("o"),
                BackupDirectory = backupDir,
                Files = files
            };
            Directory.CreateDirectory(patchDataDir);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            WriteAtomic(StatePath, serializer.Serialize(state) + Environment.NewLine);
            return state;
        }

        private PatchState LoadState()
        {
            if (!File.Exists(StatePath)) return null;
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            PatchState state = serializer.Deserialize<PatchState>(File.ReadAllText(StatePath));
            if (state == null || String.IsNullOrWhiteSpace(state.BackupDirectory) || state.Files == null)
                throw new InvalidDataException("O estado do backup está inválido: " + StatePath);
            return state;
        }

        private static string Sha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
        }

        private static void WriteAtomic(string path, string text)
        {
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            string temp = path + ".meccha-lite.tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }

        private static List<KeyValuePair<string, string>> Pairs(params string[] items)
        {
            List<KeyValuePair<string, string>> result = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < items.Length; i += 2)
                result.Add(new KeyValuePair<string, string>(items[i], items[i + 1]));
            return result;
        }

        private static string SetIniSection(string text, string section,
            List<KeyValuePair<string, string>> values)
        {
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            List<string> lines = text.Length == 0
                ? new List<string>()
                : Regex.Split(text, "\r?\n").ToList();
            string header = "[" + section + "]";
            int start = -1;
            int end = lines.Count;
            for (int i = 0; i < lines.Count; i++)
            {
                if (String.Equals(lines[i].Trim(), header, StringComparison.OrdinalIgnoreCase))
                {
                    start = i;
                    for (int j = i + 1; j < lines.Count; j++)
                    {
                        if (Regex.IsMatch(lines[j].Trim(), "^\\[.+\\]$")) { end = j; break; }
                    }
                    break;
                }
            }

            if (start < 0)
            {
                string prefix = text.TrimEnd('\r', '\n');
                if (prefix.Length > 0) prefix += newline + newline;
                List<string> body = new List<string> { header };
                body.AddRange(values.Select(v => v.Key + "=" + v.Value));
                return prefix + String.Join(newline, body) + newline;
            }

            Dictionary<string, string> desired = values.ToDictionary(v => v.Key, v => v.Value,
                StringComparer.OrdinalIgnoreCase);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> output = new List<string>();
            for (int i = 0; i < lines.Count; i++)
            {
                if (i != start) { output.Add(lines[i]); continue; }
                output.Add(lines[i]);
                for (int j = start + 1; j < end; j++)
                {
                    Match match = Regex.Match(lines[j], "^\\s*([^;#][^=]*?)\\s*=");
                    if (match.Success)
                    {
                        string key = match.Groups[1].Value.Trim();
                        string value;
                        if (desired.TryGetValue(key, out value))
                        {
                            if (seen.Add(key)) output.Add(key + "=" + value);
                            continue;
                        }
                    }
                    output.Add(lines[j]);
                }
                foreach (KeyValuePair<string, string> pair in values)
                    if (seen.Add(pair.Key)) output.Add(pair.Key + "=" + pair.Value);
                i = end - 1;
            }
            return String.Join(newline, output);
        }

        private static string F(decimal value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static bool TryGetDecimal(string text, string key, out decimal value)
        {
            value = 0m;
            Match match = Regex.Match(text, "(?im)^\\s*" + Regex.Escape(key) + "\\s*=\\s*([^;\\r\\n]+)");
            return match.Success && Decimal.TryParse(match.Groups[1].Value.Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out value);
        }

        private static int GetInt(string text, string key, int fallback)
        {
            decimal value;
            return TryGetDecimal(text, key, out value) ? (int)value : fallback;
        }

        private static void SetDecimalFromIni(NumericUpDown control, string text, string key)
        {
            decimal value;
            if (TryGetDecimal(text, key, out value)) SetNumericSafe(control, value);
        }

        private static void SetNumericSafe(NumericUpDown control, decimal value)
        {
            control.Value = Math.Max(control.Minimum, Math.Min(control.Maximum, value));
        }
    }
}
