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
            this.tbox_check = new System.Windows.Forms.TextBox();
            this.tableLayoutPanel1 = new System.Windows.Forms.TableLayoutPanel();
            this.panel1 = new System.Windows.Forms.Panel();
            this.btn_refineDetection = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.nud_weight = new System.Windows.Forms.NumericUpDown();
            this.btn_createCheck = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.winvid)).BeginInit();
            this.tableLayoutPanel1.SuspendLayout();
            this.panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nud_weight)).BeginInit();
            this.SuspendLayout();
            // 
            // winvid
            // 
            this.winvid.Location = new System.Drawing.Point(3, 2);
            this.winvid.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.winvid.Name = "winvid";
            this.winvid.Size = new System.Drawing.Size(1340, 1004);
            this.winvid.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.winvid.TabIndex = 0;
            this.winvid.TabStop = false;
            // 
            // adminButton
            // 
            this.adminButton.AutoSize = true;
            this.adminButton.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.adminButton.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.adminButton.ForeColor = System.Drawing.Color.White;
            this.adminButton.Location = new System.Drawing.Point(66, 737);
            this.adminButton.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.adminButton.Name = "adminButton";
            this.adminButton.Size = new System.Drawing.Size(365, 55);
            this.adminButton.TabIndex = 3;
            this.adminButton.Tag = "false";
            this.adminButton.Text = "Панель администратора";
            this.adminButton.UseVisualStyleBackColor = false;
            this.adminButton.Click += new System.EventHandler(this.adminButton_Click);
            // 
            // tbox_check
            // 
            this.tbox_check.AllowDrop = true;
            this.tbox_check.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.tbox_check.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.tbox_check.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.tbox_check.ForeColor = System.Drawing.Color.White;
            this.tbox_check.Location = new System.Drawing.Point(3, 73);
            this.tbox_check.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.tbox_check.Multiline = true;
            this.tbox_check.Name = "tbox_check";
            this.tbox_check.ReadOnly = true;
            this.tbox_check.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.tbox_check.Size = new System.Drawing.Size(532, 535);
            this.tbox_check.TabIndex = 6;
            this.tbox_check.Text = "Нажмите кнопку составления чека!";
            // 
            // tableLayoutPanel1
            // 
            this.tableLayoutPanel1.ColumnCount = 2;
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 70F));
            this.tableLayoutPanel1.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 30F));
            this.tableLayoutPanel1.Controls.Add(this.panel1, 1, 0);
            this.tableLayoutPanel1.Controls.Add(this.winvid, 0, 0);
            this.tableLayoutPanel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tableLayoutPanel1.Location = new System.Drawing.Point(0, 0);
            this.tableLayoutPanel1.Name = "tableLayoutPanel1";
            this.tableLayoutPanel1.RowCount = 1;
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tableLayoutPanel1.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 75F));
            this.tableLayoutPanel1.Size = new System.Drawing.Size(1924, 1055);
            this.tableLayoutPanel1.TabIndex = 7;
            this.tableLayoutPanel1.Paint += new System.Windows.Forms.PaintEventHandler(this.tableLayoutPanel1_Paint);
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.btn_refineDetection);
            this.panel1.Controls.Add(this.label1);
            this.panel1.Controls.Add(this.nud_weight);
            this.panel1.Controls.Add(this.adminButton);
            this.panel1.Controls.Add(this.btn_createCheck);
            this.panel1.Controls.Add(this.tbox_check);
            this.panel1.Location = new System.Drawing.Point(1349, 3);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(572, 1003);
            this.panel1.TabIndex = 8;
            // 
            // btn_refineDetection
            // 
            this.btn_refineDetection.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.btn_refineDetection.Font = new System.Drawing.Font("Microsoft Sans Serif", 24F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btn_refineDetection.Location = new System.Drawing.Point(110, 894);
            this.btn_refineDetection.Name = "btn_refineDetection";
            this.btn_refineDetection.Size = new System.Drawing.Size(255, 58);
            this.btn_refineDetection.TabIndex = 10;
            this.btn_refineDetection.Text = "Уточнить";
            this.btn_refineDetection.UseVisualStyleBackColor = false;
            this.btn_refineDetection.Visible = false;
            this.btn_refineDetection.Click += new System.EventHandler(this.btn_refineDetection_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 19.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label1.Location = new System.Drawing.Point(59, 674);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(136, 38);
            this.label1.TabIndex = 9;
            this.label1.Text = "Вес (г): ";
            // 
            // nud_weight
            // 
            this.nud_weight.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.nud_weight.Font = new System.Drawing.Font("Microsoft Sans Serif", 22.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.nud_weight.ForeColor = System.Drawing.Color.White;
            this.nud_weight.Increment = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.nud_weight.Location = new System.Drawing.Point(201, 674);
            this.nud_weight.Maximum = new decimal(new int[] {
            5000,
            0,
            0,
            0});
            this.nud_weight.Name = "nud_weight";
            this.nud_weight.Size = new System.Drawing.Size(120, 49);
            this.nud_weight.TabIndex = 8;
            // 
            // btn_createCheck
            // 
            this.btn_createCheck.AutoSize = true;
            this.btn_createCheck.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.btn_createCheck.Font = new System.Drawing.Font("Microsoft Sans Serif", 24F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btn_createCheck.ForeColor = System.Drawing.Color.White;
            this.btn_createCheck.Location = new System.Drawing.Point(74, 808);
            this.btn_createCheck.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btn_createCheck.Name = "btn_createCheck";
            this.btn_createCheck.Size = new System.Drawing.Size(357, 71);
            this.btn_createCheck.TabIndex = 5;
            this.btn_createCheck.Text = "Составить чек";
            this.btn_createCheck.UseVisualStyleBackColor = false;
            this.btn_createCheck.Click += new System.EventHandler(this.btn_createCheck_Click);
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(120F, 120F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.ClientSize = new System.Drawing.Size(1924, 1055);
            this.Controls.Add(this.tableLayoutPanel1);
            this.ForeColor = System.Drawing.Color.White;
            this.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.Name = "MainForm";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            ((System.ComponentModel.ISupportInitialize)(this.winvid)).EndInit();
            this.tableLayoutPanel1.ResumeLayout(false);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.nud_weight)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.PictureBox winvid;
        private System.Windows.Forms.Button adminButton;
        private System.Windows.Forms.TextBox tbox_check;
        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel1;
        private System.Windows.Forms.Button btn_createCheck;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.NumericUpDown nud_weight;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button btn_refineDetection;
    }
}

