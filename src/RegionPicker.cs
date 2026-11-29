using System;
using System.Drawing;
using System.Windows.Forms;

namespace HordeCreator
{
    /// <summary>Calque semi-transparent posé sur WoW pour sélectionner une zone à la souris.</summary>
    public class RegionPicker : Form
    {
        Point start;
        bool dragging;
        Rectangle sel;
        readonly string hint;
        public Rectangle Selection { get; private set; }

        public RegionPicker(Rectangle screenRect, string hint)
        {
            this.hint = hint;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screenRect;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.Black;
            Opacity = 0.45;
            DoubleBuffered = true;
            Cursor = Cursors.Cross;
            KeyPreview = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            base.OnKeyDown(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { dragging = true; start = e.Location; sel = Rectangle.Empty; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!dragging) return;
            sel = Rectangle.FromLTRB(Math.Min(start.X, e.X), Math.Min(start.Y, e.Y), Math.Max(start.X, e.X), Math.Max(start.Y, e.Y));
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!dragging) return;
            dragging = false;
            if (sel.Width > 6 && sel.Height > 6)
            {
                Selection = sel;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (Font f = new Font("Segoe UI", 16, FontStyle.Bold))
                e.Graphics.DrawString(hint + "   (Échap pour annuler)", f, Brushes.White, 20, 20);
            if (sel.Width > 0)
            {
                using (Pen p = new Pen(Color.Red, 3)) e.Graphics.DrawRectangle(p, sel);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 90, 90, 90))) e.Graphics.FillRectangle(b, Rectangle.Inflate(sel, -2, -2));
            }
        }
    }
}
