using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace HordeCreator
{
    public class MainForm : Form
    {
        // Couleurs
        static readonly Color Bg = Color.FromArgb(22, 18, 16);
        static readonly Color Panel1 = Color.FromArgb(34, 28, 25);
        static readonly Color Panel2 = Color.FromArgb(44, 36, 32);
        static readonly Color Txt = Color.FromArgb(236, 226, 210);
        static readonly Color Muted = Color.FromArgb(160, 148, 132);
        static readonly Color Red = Color.FromArgb(150, 26, 26);
        static readonly Color Gold = Color.FromArgb(214, 170, 80);
        static readonly Color Green = Color.FromArgb(70, 170, 90);

        class WinItem
        {
            public IntPtr Handle; public string Title;
            public override string ToString() { return Title; }
        }

        readonly Config cfg;
        Bitmap lockedRef, successRef;

        ComboBox cboWindow;
        DataGridView gridAttempt, gridReset;
        Button btnRecAttempt, btnRecReset, btnStart, btnAlarm;
        Button btnCapLocked, btnTestLocked, btnCapSuccess, btnClearSuccess, btnTestSuccess;
        PictureBox picLocked, picSuccess;
        NumericUpDown numInterval, numCheck, numThreshold, numJitter;
        TextBox txtWebhook;
        Label lblStatus, lblCount;
        ListBox lstLog;
        readonly List<Control> lockWhileRunning = new List<Control>();

        // Enregistrement
        IntPtr hookId = IntPtr.Zero;
        Native.HookProc hookProc;
        BindingList<Step> recordTarget;
        Button recordButton;
        IntPtr recordWow;
        DateTime lastRecordClick;

        // Bot
        volatile bool running;
        Thread worker;
        int attempts;

        const int HK_REC = 1, HK_STOP = 2;

        public MainForm()
        {
            cfg = Config.Load();
            BuildUi();
            LoadIntoUi();
            RefreshWindows();
        }

        // ───────────────────────────── Interface ─────────────────────────────

        void BuildUi()
        {
            Text = "Horde Character Creator";
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Bg;
            ForeColor = Txt;
            ClientSize = new Size(1060, 760);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;

            Label title = MkLabel("FOR THE HORDE", 16, 10, 190, 30, this);
            title.Font = new Font("Segoe UI", 15, FontStyle.Bold);
            title.ForeColor = Gold;
            Label sub = MkLabel("Relance la création d'un personnage Horde jusqu'à ce que le verrou de faction cède.", 214, 17, 700, 22, this);
            sub.ForeColor = Muted;

            // Fenêtre WoW
            MkLabel("Fenêtre WoW :", 16, 54, 100, 22, this);
            cboWindow = new ComboBox();
            cboWindow.DropDownStyle = ComboBoxStyle.DropDownList;
            cboWindow.SetBounds(120, 51, 520, 26);
            cboWindow.BackColor = Panel2; cboWindow.ForeColor = Txt; cboWindow.FlatStyle = FlatStyle.Flat;
            Controls.Add(cboWindow);
            lockWhileRunning.Add(cboWindow);
            lockWhileRunning.Add(MkButton("Actualiser", 650, 50, 110, 28, this, delegate { RefreshWindows(); }));

            // 1. Séquence de tentative
            GroupBox gA = MkGroup("1. Séquence de création (depuis la liste des personnages)", 16, 92, 580, 250);
            gridAttempt = MkGrid(gA, 12, 26, 556, 172, cfg.AttemptSteps);
            btnRecAttempt = MkButton("● Enregistrer", 12, 208, 170, 32, gA, delegate { ToggleRecord(cfg.AttemptSteps, btnRecAttempt); });
            btnRecAttempt.BackColor = Red;
            MkButton("Supprimer la ligne", 192, 208, 150, 32, gA, delegate { DeleteSelected(gridAttempt, cfg.AttemptSteps); });
            MkButton("Vider", 352, 208, 90, 32, gA, delegate { cfg.AttemptSteps.Clear(); });
            Button btnName = null;
            btnName = MkButton("Saisir un nom ▾", 452, 208, 116, 32, gA, delegate { ShowNameMenu(btnName); });
            lockWhileRunning.Add(gA);

            // 2. Séquence de retour
            GroupBox gR = MkGroup("2. Retour après échec (fermer l'erreur, revenir à la liste)", 16, 352, 580, 200);
            gridReset = MkGrid(gR, 12, 26, 556, 122, cfg.ResetSteps);
            btnRecReset = MkButton("● Enregistrer", 12, 158, 170, 32, gR, delegate { ToggleRecord(cfg.ResetSteps, btnRecReset); });
            btnRecReset.BackColor = Red;
            MkButton("Supprimer la ligne", 192, 158, 150, 32, gR, delegate { DeleteSelected(gridReset, cfg.ResetSteps); });
            MkButton("Vider", 352, 158, 90, 32, gR, delegate { cfg.ResetSteps.Clear(); });
            lockWhileRunning.Add(gR);

            // 3. Détection
            GroupBox gD = MkGroup("3. Détection", 612, 92, 432, 250);
            MkLabel("Zone « Horde verrouillée » (obligatoire)", 12, 24, 400, 20, gD).ForeColor = Gold;
            picLocked = MkPic(gD, 12, 46);
            btnCapLocked = MkButton("Capturer", 226, 46, 95, 30, gD, delegate { CaptureZone(true); });
            btnTestLocked = MkButton("Tester", 327, 46, 95, 30, gD, delegate { TestZone(true); });
            MkLabel("Zone « personnage créé » (optionnel)", 12, 136, 400, 20, gD).ForeColor = Gold;
            picSuccess = MkPic(gD, 12, 158);
            btnCapSuccess = MkButton("Capturer", 226, 158, 95, 30, gD, delegate { CaptureZone(false); });
            btnTestSuccess = MkButton("Tester", 327, 158, 95, 30, gD, delegate { TestZone(false); });
            btnClearSuccess = MkButton("Effacer", 226, 194, 95, 30, gD, delegate { ClearSuccess(); });
            lockWhileRunning.Add(gD);

            // 4. Réglages
            GroupBox gS = MkGroup("4. Réglages", 612, 352, 432, 200);
            numInterval = MkNum(gS, "Intervalle entre essais (s)", 12, 26, 2, 600);
            numJitter = MkNum(gS, "Variation aléatoire (%)", 12, 58, 0, 80);
            numCheck = MkNum(gS, "Attente avant vérification (ms)", 12, 90, 300, 20000);
            numCheck.Increment = 250;
            numThreshold = MkNum(gS, "Seuil de ressemblance (%)", 12, 122, 50, 99);
            MkLabel("Webhook Discord :", 12, 160, 130, 22, gS);
            txtWebhook = new TextBox();
            txtWebhook.SetBounds(140, 157, 280, 24);
            txtWebhook.BackColor = Panel2; txtWebhook.ForeColor = Txt; txtWebhook.BorderStyle = BorderStyle.FixedSingle;
            gS.Controls.Add(txtWebhook);
            lockWhileRunning.Add(gS);

            // Démarrage
            btnStart = MkButton("▶  DÉMARRER", 16, 566, 220, 54, this, delegate { if (running) StopBot("Arrêté par l'utilisateur."); else StartBot(); });
            btnStart.BackColor = Red;
            btnStart.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            lblStatus = MkLabel("Prêt.", 252, 566, 600, 28, this);
            lblStatus.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblCount = MkLabel("Essais : 0   ·   F11 : arrêter l'enregistrement   ·   F12 : arrêter le bot", 252, 596, 600, 22, this);
            lblCount.ForeColor = Muted;
            btnAlarm = MkButton("Tester l'alarme", 884, 566, 160, 30, this, delegate { ToggleAlarm(); });
            LinkLabel link = new LinkLabel();
            link.Text = "Statut Horde en direct ↗";
            link.SetBounds(884, 602, 170, 20);
            link.LinkColor = Gold; link.ActiveLinkColor = Txt;
            link.LinkClicked += delegate { Process.Start("https://hordeopen.com/"); };
            Controls.Add(link);

            lstLog = new ListBox();
            lstLog.SetBounds(16, 632, 1028, 116);
            lstLog.BackColor = Panel1; lstLog.ForeColor = Txt; lstLog.BorderStyle = BorderStyle.FixedSingle;
            lstLog.Font = new Font("Consolas", 9.5f);
            Controls.Add(lstLog);
        }

        Label MkLabel(string text, int x, int y, int w, int h, Control parent)
        {
            Label l = new Label();
            l.Text = text; l.SetBounds(x, y, w, h); l.BackColor = Color.Transparent; l.ForeColor = Txt;
            parent.Controls.Add(l);
            return l;
        }

        Button MkButton(string text, int x, int y, int w, int h, Control parent, EventHandler click)
        {
            Button b = new Button();
            b.Text = text; b.SetBounds(x, y, w, h);
            b.FlatStyle = FlatStyle.Flat; b.BackColor = Panel2; b.ForeColor = Txt;
            b.FlatAppearance.BorderColor = Color.FromArgb(90, 70, 55);
            b.Cursor = Cursors.Hand;
            b.Click += click;
            parent.Controls.Add(b);
            return b;
        }

        GroupBox MkGroup(string text, int x, int y, int w, int h)
        {
            GroupBox g = new GroupBox();
            g.Text = text; g.SetBounds(x, y, w, h); g.ForeColor = Txt; g.BackColor = Panel1;
            Controls.Add(g);
            return g;
        }

        PictureBox MkPic(Control parent, int x, int y)
        {
            PictureBox p = new PictureBox();
            p.SetBounds(x, y, 204, 80);
            p.BackColor = Color.Black; p.SizeMode = PictureBoxSizeMode.Zoom; p.BorderStyle = BorderStyle.FixedSingle;
            parent.Controls.Add(p);
            return p;
        }

        NumericUpDown MkNum(Control parent, string label, int x, int y, int min, int max)
        {
            MkLabel(label, x, y + 3, 240, 22, parent);
            NumericUpDown n = new NumericUpDown();
            n.SetBounds(x + 290, y, 110, 26);
            n.Minimum = min; n.Maximum = max;
            n.BackColor = Panel2; n.ForeColor = Txt; n.BorderStyle = BorderStyle.FixedSingle;
            parent.Controls.Add(n);
            return n;
        }

        DataGridView MkGrid(Control parent, int x, int y, int w, int h, BindingList<Step> data)
        {
            DataGridView g = new DataGridView();
            g.SetBounds(x, y, w, h);
            g.AutoGenerateColumns = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Panel2; g.BorderStyle = BorderStyle.None; g.GridColor = Color.FromArgb(70, 58, 50);
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(60, 30, 26);
            g.ColumnHeadersDefaultCellStyle.ForeColor = Txt;
            g.DefaultCellStyle.BackColor = Panel2; g.DefaultCellStyle.ForeColor = Txt;
            g.DefaultCellStyle.SelectionBackColor = Red; g.DefaultCellStyle.SelectionForeColor = Color.White;
            AddCol(g, "Nom", "Étape", 26, null);
            AddCol(g, "X", "X (0–1)", 14, "0.000");
            AddCol(g, "Y", "Y (0–1)", 14, "0.000");
            AddCol(g, "DelaiMs", "Pause (ms)", 16, null);
            AddCol(g, "Texte", "Texte à saisir", 26, null);
            g.DataSource = data;
            g.DataError += delegate(object s, DataGridViewDataErrorEventArgs e) { e.Cancel = true; };
            parent.Controls.Add(g);
            return g;
        }

        static void AddCol(DataGridView g, string prop, string header, int weight, string format)
        {
            DataGridViewTextBoxColumn c = new DataGridViewTextBoxColumn();
            c.DataPropertyName = prop; c.HeaderText = header; c.FillWeight = weight;
            if (format != null) c.DefaultCellStyle.Format = format;
            g.Columns.Add(c);
        }

        void LoadIntoUi()
        {
            numInterval.Value = Clamp(cfg.IntervalSec, numInterval);
            numJitter.Value = Clamp(cfg.JitterPct, numJitter);
            numCheck.Value = Clamp(cfg.CheckDelayMs, numCheck);
            numThreshold.Value = Clamp(cfg.ThresholdPct, numThreshold);
            txtWebhook.Text = cfg.Webhook;
            lockedRef = Vision.Load(Config.LockedPng);
            successRef = Vision.Load(Config.SuccessPng);
            if (cfg.LockedRect.IsEmpty) lockedRef = null;
            if (cfg.SuccessRect.IsEmpty) successRef = null;
            picLocked.Image = lockedRef;
            picSuccess.Image = successRef;
        }

        static decimal Clamp(int v, NumericUpDown n) { return Math.Max(n.Minimum, Math.Min(n.Maximum, v)); }

        void SaveFromUi()
        {
            cfg.IntervalSec = (int)numInterval.Value;
            cfg.JitterPct = (int)numJitter.Value;
            cfg.CheckDelayMs = (int)numCheck.Value;
            cfg.ThresholdPct = (int)numThreshold.Value;
            cfg.Webhook = txtWebhook.Text.Trim();
            WinItem w = cboWindow.SelectedItem as WinItem;
            if (w != null) cfg.WowTitle = w.Title;
            try { cfg.Save(); } catch (Exception ex) { Log("Impossible d'enregistrer config.ini : " + ex.Message); }
        }

        // ───────────────────────────── Fenêtres ─────────────────────────────

        void RefreshWindows()
        {
            List<WinItem> items = new List<WinItem>();
            IntPtr me = Handle;
            Native.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (h != me && Native.IsWindowVisible(h))
                {
                    string t = Native.GetTitle(h);
                    if (t.Length > 0 && t != "Program Manager") { WinItem i = new WinItem(); i.Handle = h; i.Title = t; items.Add(i); }
                }
                return true;
            }, IntPtr.Zero);

            cboWindow.Items.Clear();
            int sel = -1;
            for (int i = 0; i < items.Count; i++)
            {
                cboWindow.Items.Add(items[i]);
                if (sel < 0 && items[i].Title == cfg.WowTitle) sel = i;
            }
            if (sel < 0)
                for (int i = 0; i < items.Count; i++)
                {
                    string t = items[i].Title.ToLowerInvariant();
                    if (t.Contains("world of warcraft") || t == "wow" || t.Contains("wow:")) { sel = i; break; }
                }
            if (sel >= 0) cboWindow.SelectedIndex = sel;
            else Log("Fenêtre WoW non trouvée automatiquement : lance le jeu puis clique sur Actualiser.");
        }

        IntPtr CurrentWow()
        {
            WinItem w = cboWindow.SelectedItem as WinItem;
            if (w == null) return IntPtr.Zero;
            if (Native.IsWindow(w.Handle)) return w.Handle;
            RefreshWindows();
            w = cboWindow.SelectedItem as WinItem;
            return w != null && Native.IsWindow(w.Handle) ? w.Handle : IntPtr.Zero;
        }

        IntPtr RequireWow()
        {
            IntPtr h = CurrentWow();
            if (h == IntPtr.Zero)
                MessageBox.Show(this, "Choisis d'abord la fenêtre de WoW dans la liste (le jeu doit être lancé, en mode fenêtré ou fenêtré plein écran).",
                    "Fenêtre WoW", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return h;
        }

        // ───────────────────────────── Enregistrement des clics ─────────────────────────────

        void ToggleRecord(BindingList<Step> target, Button btn)
        {
            if (recordTarget != null) { StopRecording(); return; }
            IntPtr wow = RequireWow();
            if (wow == IntPtr.Zero) return;
            if (target.Count > 0)
            {
                DialogResult r = MessageBox.Show(this, "Remplacer les étapes existantes ?\n\nOui : on repart de zéro\nNon : les nouveaux clics s'ajoutent à la fin",
                    "Enregistrement", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                if (r == DialogResult.Cancel) return;
                if (r == DialogResult.Yes) target.Clear();
            }
            recordTarget = target;
            recordButton = btn;
            recordWow = wow;
            lastRecordClick = DateTime.MinValue;
            hookProc = HookCallback;
            hookId = Native.SetWindowsHookEx(14 /* WH_MOUSE_LL */, hookProc, Native.GetModuleHandle(null), 0);
            if (hookId == IntPtr.Zero) { Log("Impossible d'écouter la souris (erreur " + Marshal.GetLastWin32Error() + ")."); recordTarget = null; return; }
            btn.Text = "■ Arrêter (F11)";
            btnRecAttempt.Enabled = btn == btnRecAttempt;
            btnRecReset.Enabled = btn == btnRecReset;
            btnStart.Enabled = false;
            Log("Enregistrement : fais tes clics dans WoW normalement, puis F11 pour terminer.");
            Native.Focus(wow);
        }

        void StopRecording()
        {
            if (hookId != IntPtr.Zero) { Native.UnhookWindowsHookEx(hookId); hookId = IntPtr.Zero; }
            if (recordButton != null) recordButton.Text = "● Enregistrer";
            Log("Enregistrement terminé : " + (recordTarget != null ? recordTarget.Count : 0) + " étape(s).");
            recordTarget = null; recordButton = null;
            btnRecAttempt.Enabled = btnRecReset.Enabled = btnStart.Enabled = true;
            SaveFromUi();
            Activate();
        }

        IntPtr HookCallback(int code, IntPtr w, IntPtr l)
        {
            if (code >= 0 && w.ToInt32() == 0x0201 /* WM_LBUTTONDOWN */)
            {
                MSLLHOOKSTRUCT info = (MSLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(MSLLHOOKSTRUCT));
                BeginInvoke(new Action<Point, DateTime>(OnRecordedClick), new Point(info.pt.X, info.pt.Y), DateTime.Now);
            }
            return Native.CallNextHookEx(hookId, code, w, l);
        }

        void OnRecordedClick(Point pt, DateTime when)
        {
            if (recordTarget == null) return;
            if (Native.RootWindowAt(pt) != recordWow) return; // clic hors de WoW : ignoré
            Rectangle r = Native.ClientRectOnScreen(recordWow);
            if (!r.Contains(pt) || r.Width < 10 || r.Height < 10) return;

            if (recordTarget.Count > 0 && lastRecordClick != DateTime.MinValue)
            {
                int elapsed = (int)(when - lastRecordClick).TotalMilliseconds;
                recordTarget[recordTarget.Count - 1].DelaiMs = Math.Max(400, Math.Min(15000, elapsed));
            }
            lastRecordClick = when;
            Step s = new Step();
            s.Nom = "Clic " + (recordTarget.Count + 1);
            s.X = Math.Round((double)(pt.X - r.X) / r.Width, 4);
            s.Y = Math.Round((double)(pt.Y - r.Y) / r.Height, 4);
            s.DelaiMs = 1500;
            recordTarget.Add(s);
            Log("  + " + s.Nom + " (" + s.X.ToString("0.000") + " ; " + s.Y.ToString("0.000") + ")");
        }

        void ShowNameMenu(Button anchor)
        {
            ContextMenuStrip m = new ContextMenuStrip();
            m.Items.Add("Nom principal aléatoire  {nom}", null, delegate { SetTextOnSelected("{nom}"); });
            m.Items.Add("Nom secondaire aléatoire  {nom2}", null, delegate { SetTextOnSelected("{nom2}"); });
            m.Items.Add("Aucune saisie (simple clic)", null, delegate { SetTextOnSelected(""); });
            m.Show(anchor, new Point(0, anchor.Height));
        }

        void SetTextOnSelected(string text)
        {
            if (gridAttempt.CurrentRow == null || gridAttempt.CurrentRow.Index < 0 || gridAttempt.CurrentRow.Index >= cfg.AttemptSteps.Count)
            {
                MessageBox.Show(this, "Sélectionne d'abord la ligne du clic dans le champ de nom.", "Saisir un nom");
                return;
            }
            Step s = cfg.AttemptSteps[gridAttempt.CurrentRow.Index];
            s.Texte = text;
            if (text == "{nom}") s.Nom = "Champ nom principal";
            else if (text == "{nom2}") s.Nom = "Champ nom secondaire";
            if (s.DelaiMs < 800) s.DelaiMs = 800;
            SaveFromUi();
        }

        void DeleteSelected(DataGridView g, BindingList<Step> list)
        {
            List<int> idx = new List<int>();
            foreach (DataGridViewRow row in g.SelectedRows) idx.Add(row.Index);
            idx.Sort(); idx.Reverse();
            foreach (int i in idx) if (i >= 0 && i < list.Count) list.RemoveAt(i);
        }

        // ───────────────────────────── Zones de détection ─────────────────────────────

        void CaptureZone(bool locked)
        {
            IntPtr wow = RequireWow();
            if (wow == IntPtr.Zero) return;
            string hint = locked
                ? "Encadre le message qui dit que la Horde est verrouillée"
                : "Encadre ce qui prouve que le personnage est créé";

            WindowState = FormWindowState.Minimized;
            Native.Focus(wow);
            Thread.Sleep(250);
            Rectangle client = Native.ClientRectOnScreen(wow);
            Rectangle sel = Rectangle.Empty;
            using (RegionPicker p = new RegionPicker(client, hint))
            {
                if (p.ShowDialog() == DialogResult.OK) sel = p.Selection;
            }
            Application.DoEvents();
            Thread.Sleep(250); // laisse le calque disparaître avant la capture

            if (!sel.IsEmpty)
            {
                Rectangle screen = new Rectangle(client.X + sel.X, client.Y + sel.Y, sel.Width, sel.Height);
                Bitmap bmp = Vision.Capture(screen);
                RectangleF rel = new RectangleF((float)sel.X / client.Width, (float)sel.Y / client.Height,
                                                (float)sel.Width / client.Width, (float)sel.Height / client.Height);
                if (locked)
                {
                    lockedRef = bmp; cfg.LockedRect = rel; picLocked.Image = bmp;
                    bmp.Save(Config.LockedPng, System.Drawing.Imaging.ImageFormat.Png);
                }
                else
                {
                    successRef = bmp; cfg.SuccessRect = rel; picSuccess.Image = bmp;
                    bmp.Save(Config.SuccessPng, System.Drawing.Imaging.ImageFormat.Png);
                }
                SaveFromUi();
                Log("Zone « " + (locked ? "verrouillée" : "succès") + " » capturée (" + sel.Width + "×" + sel.Height + " px).");
            }
            WindowState = FormWindowState.Normal;
            Activate();
        }

        void TestZone(bool locked)
        {
            Bitmap reference = locked ? lockedRef : successRef;
            RectangleF rel = locked ? cfg.LockedRect : cfg.SuccessRect;
            if (reference == null) { Log("Capture d'abord la zone."); return; }
            IntPtr wow = RequireWow();
            if (wow == IntPtr.Zero) return;
            WindowState = FormWindowState.Minimized;
            Native.Focus(wow);
            Thread.Sleep(400);
            double sim = Vision.CompareScreen(reference, rel, Native.ClientRectOnScreen(wow));
            WindowState = FormWindowState.Normal;
            Activate();
            Log("Ressemblance avec la zone « " + (locked ? "verrouillée" : "succès") + " » : " + Pct(sim) +
                " (seuil " + numThreshold.Value + " %) → " + (sim * 100 >= (double)numThreshold.Value ? "CORRESPOND" : "ne correspond pas"));
        }

        void ClearSuccess()
        {
            successRef = null; picSuccess.Image = null; cfg.SuccessRect = RectangleF.Empty;
            try { if (System.IO.File.Exists(Config.SuccessPng)) System.IO.File.Delete(Config.SuccessPng); } catch { }
            SaveFromUi();
        }

        static string Pct(double v) { return (v * 100).ToString("0.0") + " %"; }

        // ───────────────────────────── Bot ─────────────────────────────

        class RunSettings
        {
            public IntPtr Wow;
            public List<Step> Attempt = new List<Step>(), Reset = new List<Step>();
            public int IntervalMs, JitterPct, CheckDelayMs;
            public double Threshold;
            public Bitmap LockedRef, SuccessRef;
            public RectangleF LockedRect, SuccessRect;
            public string Webhook;
        }

        void StartBot()
        {
            IntPtr wow = RequireWow();
            if (wow == IntPtr.Zero) return;
            if (cfg.AttemptSteps.Count == 0) { MessageBox.Show(this, "Enregistre d'abord la séquence de création (étape 1).", "Incomplet"); return; }
            if (lockedRef == null) { MessageBox.Show(this, "Capture d'abord la zone « Horde verrouillée » (étape 3).", "Incomplet"); return; }
            gridAttempt.EndEdit(); gridReset.EndEdit();
            SaveFromUi();
            Alarm.Stop(); UpdateAlarmButton();

            RunSettings rs = new RunSettings();
            rs.Wow = wow;
            foreach (Step s in cfg.AttemptSteps) rs.Attempt.Add(s.Clone());
            foreach (Step s in cfg.ResetSteps) rs.Reset.Add(s.Clone());
            rs.IntervalMs = cfg.IntervalSec * 1000;
            rs.JitterPct = cfg.JitterPct;
            rs.CheckDelayMs = cfg.CheckDelayMs;
            rs.Threshold = cfg.ThresholdPct / 100.0;
            rs.LockedRef = new Bitmap(lockedRef); rs.LockedRect = cfg.LockedRect;
            if (successRef != null) { rs.SuccessRef = new Bitmap(successRef); rs.SuccessRect = cfg.SuccessRect; }
            rs.Webhook = cfg.Webhook;

            attempts = 0;
            running = true;
            foreach (Control c in lockWhileRunning) c.Enabled = false;
            btnStart.Text = "■  ARRÊTER (F12)";
            btnStart.BackColor = Color.FromArgb(80, 70, 64);
            SetStatus("En cours…", Gold);
            Log("Démarrage. Ne touche pas à la souris pendant les essais. F12 pour arrêter.");
            worker = new Thread(delegate() { Worker(rs); });
            worker.IsBackground = true;
            worker.Start();
        }

        void StopBot(string reason)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(StopBot), reason); return; }
            bool wasRunning = running;
            running = false;
            foreach (Control c in lockWhileRunning) c.Enabled = true;
            btnStart.Text = "▶  DÉMARRER";
            btnStart.BackColor = Red;
            if (wasRunning && reason != null) { SetStatus(reason, Txt); Log(reason); }
        }

        void Worker(RunSettings rs)
        {
            Random rnd = new Random();
            int unknown = 0;
            try
            {
                while (running)
                {
                    if (!Native.IsWindow(rs.Wow)) { StopBot("Fenêtre WoW fermée : arrêt."); return; }
                    attempts++;
                    SetCount();
                    SetStatus("Essai n° " + attempts + "…", Gold);
                    curNom = Names.Next();
                    curNom2 = Names.Next();
                    while (curNom2 == curNom) curNom2 = Names.Next();
                    if (UsesNames(rs.Attempt)) Log("Essai " + attempts + " : noms « " + curNom + " » / « " + curNom2 + " »");

                    if (!RunSteps(rs.Wow, rs.Attempt)) { if (!running) return; SleepI(3000); continue; }
                    if (!SleepI(rs.CheckDelayMs)) return;

                    Rectangle client = Native.ClientRectOnScreen(rs.Wow);
                    double simL = Vision.CompareScreen(rs.LockedRef, rs.LockedRect, client);
                    bool success = false;

                    if (simL >= rs.Threshold)
                    {
                        unknown = 0;
                        Log("Essai " + attempts + " : Horde verrouillée (" + Pct(simL) + ").");
                    }
                    else if (rs.SuccessRef != null)
                    {
                        double simS = Vision.CompareScreen(rs.SuccessRef, rs.SuccessRect, client);
                        if (simS >= rs.Threshold) success = true;
                        else
                        {
                            unknown++;
                            Log("Essai " + attempts + " : écran inconnu (verrou " + Pct(simL) + ", succès " + Pct(simS) + ").");
                            if (unknown >= 5) { Finish(rs, false); return; }
                        }
                    }
                    else
                    {
                        // Pas de zone succès : on confirme que le message de verrou n'apparaît vraiment pas.
                        success = true;
                        for (int i = 0; i < 2 && success; i++)
                        {
                            if (!SleepI(1500)) return;
                            double again = Vision.CompareScreen(rs.LockedRef, rs.LockedRect, Native.ClientRectOnScreen(rs.Wow));
                            if (again >= rs.Threshold) { success = false; Log("Essai " + attempts + " : Horde verrouillée (" + Pct(again) + ", apparue en retard)."); }
                        }
                    }

                    if (success) { Finish(rs, true); return; }

                    if (rs.Reset.Count > 0 && !RunSteps(rs.Wow, rs.Reset) && !running) return;

                    double factor = 1 + (rnd.NextDouble() * 2 - 1) * rs.JitterPct / 100.0;
                    int wait = Math.Max(500, (int)(rs.IntervalMs * factor));
                    SetStatus("Verrouillée. Prochain essai dans " + (wait / 1000.0).ToString("0.0") + " s", Txt);
                    if (!SleepI(wait)) return;
                }
            }
            catch (Exception ex)
            {
                StopBot("Erreur : " + ex.Message);
            }
        }

        bool RunSteps(IntPtr wow, List<Step> steps)
        {
            foreach (Step s in steps)
            {
                if (!running) return false;
                if (!Native.Focus(wow))
                {
                    Log("Impossible de mettre WoW au premier plan. Nouvel essai bientôt.");
                    return false;
                }
                Rectangle r = Native.ClientRectOnScreen(wow);
                if (r.Width < 10 || r.Height < 10) { Log("Fenêtre WoW réduite ou invisible."); return false; }
                Native.Click(r.X + (int)Math.Round(s.X * r.Width), r.Y + (int)Math.Round(s.Y * r.Height));
                string text = Names.Expand(s.Texte, curNom, curNom2);
                if (!string.IsNullOrEmpty(text))
                {
                    if (!SleepI(250)) return false;
                    Native.TypeText(text);
                }
                if (!SleepI(s.DelaiMs)) return false;
            }
            return true;
        }

        string curNom = "", curNom2 = "";

        static bool UsesNames(List<Step> steps)
        {
            foreach (Step s in steps) if (!string.IsNullOrEmpty(s.Texte) && s.Texte.Contains("{nom")) return true;
            return false;
        }

        bool SleepI(int ms)
        {
            DateTime end = DateTime.Now.AddMilliseconds(ms);
            while (DateTime.Now < end)
            {
                if (!running) return false;
                Thread.Sleep(50);
            }
            return running;
        }

        void Finish(RunSettings rs, bool success)
        {
            running = false;
            string msg = success
                ? "POUR LA HORDE ! Personnage créé après " + attempts + " essai(s)" + (UsesNames(rs.Attempt) ? " : " + curNom + " / " + curNom2 : "") + "."
                : "Arrêt : 5 écrans inconnus d'affilée. Va vérifier ce qui se passe dans WoW.";
            BeginInvoke(new Action(delegate
            {
                StopBot(null);
                SetStatus(success ? "✔ " + msg : "⚠ " + msg, success ? Green : Gold);
                Log(msg);
                Alarm.Start(); UpdateAlarmButton();
                WindowState = FormWindowState.Normal;
                Native.FlashWindow(Handle, true);
                Activate();
            }));
            if (!string.IsNullOrEmpty(rs.Webhook)) SendWebhook(rs.Webhook, (success ? "✅ " : "⚠️ ") + msg);
        }

        void SendWebhook(string url, string message)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
                    using (WebClient wc = new WebClient())
                    {
                        wc.Encoding = Encoding.UTF8;
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json";
                        wc.UploadString(url, "{\"content\":\"" + message.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"}");
                    }
                    Log("Notification Discord envoyée.");
                }
                catch (Exception ex) { Log("Échec de la notification Discord : " + ex.Message); }
            });
        }

        // ───────────────────────────── Divers ─────────────────────────────

        void ToggleAlarm()
        {
            if (Alarm.IsPlaying) Alarm.Stop(); else Alarm.Start();
            UpdateAlarmButton();
        }

        void UpdateAlarmButton() { btnAlarm.Text = Alarm.IsPlaying ? "Couper l'alarme" : "Tester l'alarme"; }

        void SetStatus(string s, Color c)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string, Color>(SetStatus), s, c); return; }
            lblStatus.Text = s; lblStatus.ForeColor = c;
        }

        void SetCount()
        {
            if (InvokeRequired) { BeginInvoke(new Action(SetCount)); return; }
            lblCount.Text = "Essais : " + attempts + "   ·   F11 : arrêter l'enregistrement   ·   F12 : arrêter le bot";
        }

        void Log(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), s); return; }
            lstLog.Items.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "  " + s);
            while (lstLog.Items.Count > 500) lstLog.Items.RemoveAt(lstLog.Items.Count - 1);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.RegisterHotKey(Handle, HK_REC, 0, 0x7A);  // F11
            Native.RegisterHotKey(Handle, HK_STOP, 0, 0x7B); // F12
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312) // WM_HOTKEY
            {
                int id = m.WParam.ToInt32();
                if (id == HK_REC && recordTarget != null) StopRecording();
                else if (id == HK_STOP)
                {
                    if (running) StopBot("Arrêté (F12).");
                    if (Alarm.IsPlaying) { Alarm.Stop(); UpdateAlarmButton(); }
                }
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            running = false;
            if (recordTarget != null) StopRecording();
            Alarm.Stop();
            Native.UnregisterHotKey(Handle, HK_REC);
            Native.UnregisterHotKey(Handle, HK_STOP);
            SaveFromUi();
            base.OnFormClosing(e);
        }
    }
}
