using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.Tabs
{
    internal static class PlainStyle
    {
        public static readonly Font UiFont = new Font("微软雅黑", 9F, FontStyle.Regular);
        public static readonly Font UiBoldFont = new Font("微软雅黑", 9F, FontStyle.Bold);

        public static void ApplyPlainGrid(DataGridView grid)
        {
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.GridColor = Color.FromArgb(215, 215, 215);
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 26;
            grid.RowTemplate.Height = 24;

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(242, 242, 242),
                ForeColor = Color.Black,
                SelectionBackColor = Color.FromArgb(232, 232, 232),
                SelectionForeColor = Color.Black,
                Font = UiBoldFont,
                Alignment = DataGridViewContentAlignment.MiddleLeft
            };

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = Color.Black,
                SelectionBackColor = Color.FromArgb(224, 224, 224),
                SelectionForeColor = Color.Black,
                Font = UiFont
            };
        }

        public static Button CreateButton(string text, int x, int y, int width, int height)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(width, height);
            btn.FlatStyle = FlatStyle.Standard;
            btn.UseVisualStyleBackColor = true;
            btn.ForeColor = Color.Black;
            btn.Font = UiFont;
            return btn;
        }
    }
}
