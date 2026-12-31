using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LockKeys
{
    public partial class About : Form
    {
        public About()
        {
            InitializeComponent();
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.linkLabel1.LinkVisited = true;
            System.Diagnostics.Process.Start("https://github.com/FikuSystems/LockKeys.Main#ReadMe");
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void buttonUninstall_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                this,
                "Uninstall LockKeys?\r\n\r\nThis removes LockKeys, its settings, and its startup entry.",
                "Uninstall LockKeys",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                return;
            }

            try
            {
                Installer.Uninstall();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "LockKeys could not be completely uninstalled.\r\n\r\n" + ex.Message,
                    "Uninstall LockKeys",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            Application.Exit();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            OSL osl = new OSL();
            osl.Show();
        }

        private void About_Load(object sender, EventArgs e)
        {
            gradients();
            CurVer.Text = Application.ProductVersion.ToString();
        }
        private void gradients()
        {
            panel1.Paint += (sender, e) =>
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    panel1.ClientRectangle,
                    Color.FromArgb(255, 102, 0),
                    Color.FromArgb(179, 71, 0),
                    LinearGradientMode.Vertical))
                {
                    e.Graphics.FillRectangle(brush, panel1.ClientRectangle); ;
                }
            };

        }
    }
}
