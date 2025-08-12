namespace CVI
{
    partial class MainForm
    {
        /// <summary>
        /// Обязательная переменная конструктора.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Освободить все используемые ресурсы.
        /// </summary>
        /// <param name="disposing">истинно, если управляемый ресурс должен быть удален; иначе ложно.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Код, автоматически созданный конструктором форм Windows

        /// <summary>
        /// Требуемый метод для поддержки конструктора — не изменяйте 
        /// содержимое этого метода с помощью редактора кода.
        /// </summary>
        private void InitializeComponent()
        {
            this.winvid = new System.Windows.Forms.PictureBox();
            this.adminButton = new System.Windows.Forms.Button();
            this.markupPicture = new System.Windows.Forms.PictureBox();
            this.markup = new System.Windows.Forms.Button();
            this.textboxFromPyt = new System.Windows.Forms.TextBox();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.winvid)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.markupPicture)).BeginInit();
            this.SuspendLayout();
            // 
            // winvid
            // 
            this.winvid.Location = new System.Drawing.Point(114, 86);
            this.winvid.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.winvid.Name = "winvid";
            this.winvid.Size = new System.Drawing.Size(1145, 732);
            this.winvid.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.winvid.TabIndex = 0;
            this.winvid.TabStop = false;
            this.winvid.Click += new System.EventHandler(this.winvid_Click);
            // 
            // adminButton
            // 
            this.adminButton.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.adminButton.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.adminButton.ForeColor = System.Drawing.Color.White;
            this.adminButton.Location = new System.Drawing.Point(114, 1075);
            this.adminButton.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.adminButton.Name = "adminButton";
            this.adminButton.Size = new System.Drawing.Size(412, 69);
            this.adminButton.TabIndex = 3;
            this.adminButton.Tag = "false";
            this.adminButton.Text = "Панель администратора";
            this.adminButton.UseVisualStyleBackColor = false;
            this.adminButton.Click += new System.EventHandler(this.adminButton_Click);
            // 
            // markupPicture
            // 
            this.markupPicture.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.markupPicture.Location = new System.Drawing.Point(1364, 86);
            this.markupPicture.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.markupPicture.Name = "markupPicture";
            this.markupPicture.Size = new System.Drawing.Size(957, 732);
            this.markupPicture.TabIndex = 4;
            this.markupPicture.TabStop = false;
            // 
            // markup
            // 
            this.markup.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.markup.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.markup.ForeColor = System.Drawing.Color.White;
            this.markup.Location = new System.Drawing.Point(213, 985);
            this.markup.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.markup.Name = "markup";
            this.markup.Size = new System.Drawing.Size(232, 68);
            this.markup.TabIndex = 5;
            this.markup.Text = "Разметить";
            this.markup.UseVisualStyleBackColor = false;
            this.markup.Click += new System.EventHandler(this.markup_Click);
            // 
            // textboxFromPyt
            // 
            this.textboxFromPyt.AllowDrop = true;
            this.textboxFromPyt.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.textboxFromPyt.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.textboxFromPyt.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.textboxFromPyt.ForeColor = System.Drawing.Color.White;
            this.textboxFromPyt.Location = new System.Drawing.Point(612, 919);
            this.textboxFromPyt.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.textboxFromPyt.Multiline = true;
            this.textboxFromPyt.Name = "textboxFromPyt";
            this.textboxFromPyt.ReadOnly = true;
            this.textboxFromPyt.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.textboxFromPyt.Size = new System.Drawing.Size(1708, 490);
            this.textboxFromPyt.TabIndex = 6;
            this.textboxFromPyt.Text = "Нажмите кнопку разметки для составления чека!";
            this.textboxFromPyt.TextChanged += new System.EventHandler(this.textboxFromPyt_TextChanged);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label1.Location = new System.Drawing.Point(1357, 27);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(486, 40);
            this.label1.TabIndex = 7;
            this.label1.Text = "Размеченная фотография";
            this.label1.Click += new System.EventHandler(this.label1_Click);
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label2.Location = new System.Drawing.Point(204, 27);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(226, 40);
            this.label2.TabIndex = 8;
            this.label2.Text = "Видеопоток";
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.ClientSize = new System.Drawing.Size(2454, 1457);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.textboxFromPyt);
            this.Controls.Add(this.markup);
            this.Controls.Add(this.markupPicture);
            this.Controls.Add(this.adminButton);
            this.Controls.Add(this.winvid);
            this.ForeColor = System.Drawing.Color.White;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.Name = "MainForm";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            ((System.ComponentModel.ISupportInitialize)(this.winvid)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.markupPicture)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.PictureBox winvid;
        private System.Windows.Forms.Button adminButton;
        private System.Windows.Forms.PictureBox markupPicture;
        private System.Windows.Forms.Button markup;
        private System.Windows.Forms.TextBox textboxFromPyt;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
    }
}

