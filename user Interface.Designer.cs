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
            this.btn_createCheck = new System.Windows.Forms.Button();
            this.tbox_check = new System.Windows.Forms.TextBox();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.winvid)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.markupPicture)).BeginInit();
            this.SuspendLayout();
            // 
            // winvid
            // 
            this.winvid.Location = new System.Drawing.Point(101, 69);
            this.winvid.Name = "winvid";
            this.winvid.Size = new System.Drawing.Size(1018, 586);
            this.winvid.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.winvid.TabIndex = 0;
            this.winvid.TabStop = false;
            // 
            // adminButton
            // 
            this.adminButton.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.adminButton.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.adminButton.ForeColor = System.Drawing.Color.White;
            this.adminButton.Location = new System.Drawing.Point(101, 860);
            this.adminButton.Name = "adminButton";
            this.adminButton.Size = new System.Drawing.Size(366, 55);
            this.adminButton.TabIndex = 3;
            this.adminButton.Tag = "false";
            this.adminButton.Text = "Панель администратора";
            this.adminButton.UseVisualStyleBackColor = false;
            this.adminButton.Click += new System.EventHandler(this.adminButton_Click);
            // 
            // markupPicture
            // 
            this.markupPicture.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.markupPicture.Location = new System.Drawing.Point(1212, 69);
            this.markupPicture.Name = "markupPicture";
            this.markupPicture.Size = new System.Drawing.Size(851, 586);
            this.markupPicture.TabIndex = 4;
            this.markupPicture.TabStop = false;
            // 
            // btn_createCheck
            // 
            this.btn_createCheck.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.btn_createCheck.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btn_createCheck.ForeColor = System.Drawing.Color.White;
            this.btn_createCheck.Location = new System.Drawing.Point(125, 757);
            this.btn_createCheck.Name = "btn_createCheck";
            this.btn_createCheck.Size = new System.Drawing.Size(299, 54);
            this.btn_createCheck.TabIndex = 5;
            this.btn_createCheck.Text = "Составить чек";
            this.btn_createCheck.UseVisualStyleBackColor = false;
            this.btn_createCheck.Click += new System.EventHandler(this.markup_Click);
            // 
            // tbox_check
            // 
            this.tbox_check.AllowDrop = true;
            this.tbox_check.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.tbox_check.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.tbox_check.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.tbox_check.ForeColor = System.Drawing.Color.White;
            this.tbox_check.Location = new System.Drawing.Point(544, 735);
            this.tbox_check.Multiline = true;
            this.tbox_check.Name = "tbox_check";
            this.tbox_check.ReadOnly = true;
            this.tbox_check.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbox_check.Size = new System.Drawing.Size(1518, 392);
            this.tbox_check.TabIndex = 6;
            this.tbox_check.Text = "Нажмите кнопку составления чека!";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label1.Location = new System.Drawing.Point(1206, 22);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(432, 36);
            this.label1.TabIndex = 7;
            this.label1.Text = "Размеченная фотография";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label2.Location = new System.Drawing.Point(181, 22);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(197, 36);
            this.label2.TabIndex = 8;
            this.label2.Text = "Видеопоток";
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.ClientSize = new System.Drawing.Size(1710, 844);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.tbox_check);
            this.Controls.Add(this.btn_createCheck);
            this.Controls.Add(this.markupPicture);
            this.Controls.Add(this.adminButton);
            this.Controls.Add(this.winvid);
            this.ForeColor = System.Drawing.Color.White;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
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
        private System.Windows.Forms.Button btn_createCheck;
        private System.Windows.Forms.TextBox tbox_check;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
    }
}

