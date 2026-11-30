using System.Drawing;
using System.Windows.Forms;

namespace _125GateApp.UI
{
    /// <summary>
    /// 极简原生 WinForms 控件辅助方法。
    /// </summary>
    public static class UiHelper
    {
        public static readonly Font BoldFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        public static readonly Font MonoFont = new Font("Consolas", 9F, FontStyle.Regular);

        public static void ConfigureGrid(DataGridView dgv)
        {
            dgv.BackgroundColor = SystemColors.Window;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.RowHeadersVisible = false;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.ReadOnly = true;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }
    }
}
