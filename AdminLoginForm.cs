using System;
using System.Drawing;
using System.Windows.Forms;

namespace CVI
{
    public partial class AdminLoginForm : Form
    {
        public AdminLoginForm()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            if (passwordBox.Text == "123") // В реальном приложении используйте хеш
            {
                this.DialogResult = DialogResult.OK;
            }
            else
            {
                MessageBox.Show("Неверный пароль!");
                this.DialogResult = DialogResult.None;
            }
        }
    }
}

