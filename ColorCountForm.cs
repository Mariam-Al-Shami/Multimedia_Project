using System;
using System.Drawing;
using System.Windows.Forms;

namespace Multimedia_Project
{
    public class ColorCountForm : Form
    {
        public int SelectedLevels { get; private set; } = 4;

        public ColorCountForm()
        {
            this.Text = "اختيار عدد الألوان";
            this.Size = new Size(260, 160);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(22, 33, 62);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            Label lbl = new Label
            {
                Text = "اختر عدد مستويات اللون:",
                AutoSize = true,
                ForeColor = Color.White,
                Location = new Point(20, 20)
            };
            Controls.Add(lbl);

            ComboBox cmb = new ComboBox
            {
                Location = new Point(20, 50),
                Width = 200,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmb.Items.AddRange(new object[] { 2, 4, 8, 16 });
            cmb.SelectedIndex = 1;
            Controls.Add(cmb);

            Button btnOk = new Button
            {
                Text = "موافق",
                Location = new Point(20, 90),
                Width = 200,
                ForeColor = Color.White
            };
            btnOk.Click += (s, e) =>
            {
                SelectedLevels = (int)cmb.SelectedItem;
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            Controls.Add(btnOk);
        }
    }
}
