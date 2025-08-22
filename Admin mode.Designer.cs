namespace CVI
{
    partial class AdminPanelForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.comboBoxModels = new System.Windows.Forms.ComboBox();
            this.fullmodelPath = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.lbl_helpChangeModel = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.label5 = new System.Windows.Forms.Label();
            this.lbl_helpWeights = new System.Windows.Forms.Label();
            this.lbl_helpLog = new System.Windows.Forms.Label();
            this.lbl_filenameweights = new System.Windows.Forms.Label();
            this.lbl_logname = new System.Windows.Forms.Label();
            this.lbl_helpCreateModel = new System.Windows.Forms.Label();
            this.label11 = new System.Windows.Forms.Label();
            this.textBox1 = new System.Windows.Forms.TextBox();
            this.textBox2 = new System.Windows.Forms.TextBox();
            this.label12 = new System.Windows.Forms.Label();
            this.textBox3 = new System.Windows.Forms.TextBox();
            this.label13 = new System.Windows.Forms.Label();
            this.chkAppendEmpty = new System.Windows.Forms.CheckBox();
            this.lbl_helpModelFreq = new System.Windows.Forms.Label();
            this.chooseModelCall = new System.Windows.Forms.NumericUpDown();
            this.label9 = new System.Windows.Forms.Label();
            this.lbl_helpConfig = new System.Windows.Forms.Label();
            this.lbl_config = new System.Windows.Forms.Label();
            this.lbl_helpDrawRate = new System.Windows.Forms.Label();
            this.chooseDrawRate = new System.Windows.Forms.NumericUpDown();
            this.label3 = new System.Windows.Forms.Label();
            this.lbl_helpTranslateFileName = new System.Windows.Forms.Label();
            this.lbl_translate = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.chooseModelCall)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.chooseDrawRate)).BeginInit();
            this.SuspendLayout();
            // 
            // comboBoxModels
            // 
            this.comboBoxModels.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.comboBoxModels.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.comboBoxModels.ForeColor = System.Drawing.SystemColors.ControlLightLight;
            this.comboBoxModels.FormattingEnabled = true;
            this.comboBoxModels.Location = new System.Drawing.Point(371, 109);
            this.comboBoxModels.Name = "comboBoxModels";
            this.comboBoxModels.Size = new System.Drawing.Size(165, 37);
            this.comboBoxModels.TabIndex = 0;
            this.comboBoxModels.SelectedIndexChanged += new System.EventHandler(this.comboBoxModels_SelectedIndexChanged);
            // 
            // fullmodelPath
            // 
            this.fullmodelPath.AutoSize = true;
            this.fullmodelPath.Font = new System.Drawing.Font("Microsoft Sans Serif", 16F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.fullmodelPath.ForeColor = System.Drawing.Color.White;
            this.fullmodelPath.Location = new System.Drawing.Point(234, 313);
            this.fullmodelPath.Name = "fullmodelPath";
            this.fullmodelPath.Size = new System.Drawing.Size(50, 31);
            this.fullmodelPath.TabIndex = 3;
            this.fullmodelPath.Text = "C:/";
            this.fullmodelPath.TextAlign = System.Drawing.ContentAlignment.TopCenter;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label1.ForeColor = System.Drawing.Color.White;
            this.label1.Location = new System.Drawing.Point(0, 308);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(228, 39);
            this.label1.TabIndex = 4;
            this.label1.Text = "Директория:";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label2.ForeColor = System.Drawing.Color.White;
            this.label2.Location = new System.Drawing.Point(642, 17);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(0, 39);
            this.label2.TabIndex = 5;
            // 
            // lbl_helpChangeModel
            // 
            this.lbl_helpChangeModel.AutoSize = true;
            this.lbl_helpChangeModel.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_helpChangeModel.ForeColor = System.Drawing.Color.White;
            this.lbl_helpChangeModel.Location = new System.Drawing.Point(24, 107);
            this.lbl_helpChangeModel.Name = "lbl_helpChangeModel";
            this.lbl_helpChangeModel.Size = new System.Drawing.Size(327, 39);
            this.lbl_helpChangeModel.TabIndex = 6;
            this.lbl_helpChangeModel.Text = "Изменить модель:";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("Microsoft Sans Serif", 28F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label4.ForeColor = System.Drawing.Color.White;
            this.label4.Location = new System.Drawing.Point(22, 17);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(484, 54);
            this.label4.TabIndex = 7;
            this.label4.Text = "ТЕКУЩАЯ МОДЕЛЬ";
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Font = new System.Drawing.Font("Microsoft Sans Serif", 28F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label5.ForeColor = System.Drawing.Color.White;
            this.label5.Location = new System.Drawing.Point(560, 17);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(552, 54);
            this.label5.TabIndex = 8;
            this.label5.Text = "ДАННЫЕ ТЕРМИНАЛА";
            // 
            // lbl_helpWeights
            // 
            this.lbl_helpWeights.AutoSize = true;
            this.lbl_helpWeights.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_helpWeights.ForeColor = System.Drawing.Color.White;
            this.lbl_helpWeights.Location = new System.Drawing.Point(569, 84);
            this.lbl_helpWeights.Name = "lbl_helpWeights";
            this.lbl_helpWeights.Size = new System.Drawing.Size(258, 39);
            this.lbl_helpWeights.TabIndex = 9;
            this.lbl_helpWeights.Text = "Веса позиций:";
            // 
            // lbl_helpLog
            // 
            this.lbl_helpLog.AutoSize = true;
            this.lbl_helpLog.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_helpLog.ForeColor = System.Drawing.Color.White;
            this.lbl_helpLog.Location = new System.Drawing.Point(569, 126);
            this.lbl_helpLog.Name = "lbl_helpLog";
            this.lbl_helpLog.Size = new System.Drawing.Size(310, 39);
            this.lbl_helpLog.TabIndex = 10;
            this.lbl_helpLog.Text = "История заказов:";
            // 
            // lbl_filenameweights
            // 
            this.lbl_filenameweights.AutoSize = true;
            this.lbl_filenameweights.Cursor = System.Windows.Forms.Cursors.Hand;
            this.lbl_filenameweights.Font = new System.Drawing.Font("Microsoft Sans Serif", 16F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_filenameweights.ForeColor = System.Drawing.Color.White;
            this.lbl_filenameweights.Location = new System.Drawing.Point(833, 92);
            this.lbl_filenameweights.Name = "lbl_filenameweights";
            this.lbl_filenameweights.Size = new System.Drawing.Size(201, 31);
            this.lbl_filenameweights.TabIndex = 11;
            this.lbl_filenameweights.Text = "файл с весами";
            this.lbl_filenameweights.Click += new System.EventHandler(this.labelweights_Click);
            // 
            // lbl_logname
            // 
            this.lbl_logname.AutoSize = true;
            this.lbl_logname.Cursor = System.Windows.Forms.Cursors.Hand;
            this.lbl_logname.Font = new System.Drawing.Font("Microsoft Sans Serif", 16F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_logname.ForeColor = System.Drawing.Color.White;
            this.lbl_logname.Location = new System.Drawing.Point(891, 131);
            this.lbl_logname.Name = "lbl_logname";
            this.lbl_logname.Size = new System.Drawing.Size(143, 31);
            this.lbl_logname.TabIndex = 12;
            this.lbl_logname.Text = "файл лога";
            this.lbl_logname.Click += new System.EventHandler(this.labellog_Click);
            // 
            // lbl_helpCreateModel
            // 
            this.lbl_helpCreateModel.AutoSize = true;
            this.lbl_helpCreateModel.Font = new System.Drawing.Font("Microsoft Sans Serif", 28F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_helpCreateModel.ForeColor = System.Drawing.Color.White;
            this.lbl_helpCreateModel.Location = new System.Drawing.Point(9, 437);
            this.lbl_helpCreateModel.Name = "lbl_helpCreateModel";
            this.lbl_helpCreateModel.Size = new System.Drawing.Size(527, 54);
            this.lbl_helpCreateModel.TabIndex = 13;
            this.lbl_helpCreateModel.Text = "СОЗДАНИЕ МОДЕЛИ";
            // 
            // label11
            // 
            this.label11.AutoSize = true;
            this.label11.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label11.ForeColor = System.Drawing.Color.White;
            this.label11.Location = new System.Drawing.Point(507, 534);
            this.label11.Name = "label11";
            this.label11.Size = new System.Drawing.Size(474, 39);
            this.label11.TabIndex = 14;
            this.label11.Text = "Директория новых данных:";
            this.label11.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // textBox1
            // 
            this.textBox1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.textBox1.Location = new System.Drawing.Point(729, 534);
            this.textBox1.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBox1.Name = "textBox1";
            this.textBox1.Size = new System.Drawing.Size(345, 22);
            this.textBox1.TabIndex = 15;
            // 
            // textBox2
            // 
            this.textBox2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.textBox2.Location = new System.Drawing.Point(744, 406);
            this.textBox2.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBox2.Name = "textBox2";
            this.textBox2.Size = new System.Drawing.Size(345, 22);
            this.textBox2.TabIndex = 17;
            // 
            // label12
            // 
            this.label12.AutoSize = true;
            this.label12.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label12.ForeColor = System.Drawing.Color.White;
            this.label12.Location = new System.Drawing.Point(821, 365);
            this.label12.Name = "label12";
            this.label12.Size = new System.Drawing.Size(190, 39);
            this.label12.TabIndex = 16;
            this.label12.Text = "Название:";
            this.label12.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // textBox3
            // 
            this.textBox3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(49)))), ((int)(((byte)(49)))), ((int)(((byte)(49)))));
            this.textBox3.Location = new System.Drawing.Point(744, 472);
            this.textBox3.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.textBox3.Name = "textBox3";
            this.textBox3.Size = new System.Drawing.Size(345, 22);
            this.textBox3.TabIndex = 19;
            // 
            // label13
            // 
            this.label13.AutoSize = true;
            this.label13.Font = new System.Drawing.Font("Microsoft Sans Serif", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label13.ForeColor = System.Drawing.Color.White;
            this.label13.Location = new System.Drawing.Point(615, 437);
            this.label13.Name = "label13";
            this.label13.Size = new System.Drawing.Size(419, 78);
            this.label13.TabIndex = 18;
            this.label13.Text = "Директория начальных \r\nвесов (опц.):";
            this.label13.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // chkAppendEmpty
            // 
            this.chkAppendEmpty.AutoSize = true;
            this.chkAppendEmpty.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.chkAppendEmpty.ForeColor = System.Drawing.SystemColors.ButtonHighlight;
            this.chkAppendEmpty.Location = new System.Drawing.Point(622, 266);
            this.chkAppendEmpty.Name = "chkAppendEmpty";
            this.chkAppendEmpty.Size = new System.Drawing.Size(340, 36);
            this.chkAppendEmpty.TabIndex = 20;
            this.chkAppendEmpty.Text = "добавлять пустые логи";
            this.chkAppendEmpty.UseVisualStyleBackColor = true;
            this.chkAppendEmpty.CheckedChanged += new System.EventHandler(this.chkAppendEmpty_CheckedChanged);
            // 
            // lbl_helpModelFreq
            // 
            this.lbl_helpModelFreq.AutoSize = true;
            this.lbl_helpModelFreq.Font = new System.Drawing.Font("Microsoft Sans Serif", 18F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_helpModelFreq.ForeColor = System.Drawing.SystemColors.ControlLightLight;
            this.lbl_helpModelFreq.Location = new System.Drawing.Point(12, 163);
            this.lbl_helpModelFreq.Name = "lbl_helpModelFreq";
            this.lbl_helpModelFreq.Size = new System.Drawing.Size(377, 36);
            this.lbl_helpModelFreq.TabIndex = 21;
            this.lbl_helpModelFreq.Text = "Частота вызова модели:\r\n";
            // 
            // chooseModelCall
            // 
            this.chooseModelCall.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.chooseModelCall.Increment = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.chooseModelCall.Location = new System.Drawing.Point(395, 164);
            this.chooseModelCall.Maximum = new decimal(new int[] {
            2000,
            0,
            0,
            0});
            this.chooseModelCall.Minimum = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.chooseModelCall.Name = "chooseModelCall";
            this.chooseModelCall.Size = new System.Drawing.Size(129, 38);
            this.chooseModelCall.TabIndex = 22;
            this.chooseModelCall.Value = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.chooseModelCall.ValueChanged += new System.EventHandler(this.chooseModelCall_ValueChanged);
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.BackColor = System.Drawing.SystemColors.Window;
            this.label9.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label9.ForeColor = System.Drawing.SystemColors.ControlText;
            this.label9.Location = new System.Drawing.Point(458, 167);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(45, 29);
            this.label9.TabIndex = 23;
            this.label9.Text = "мс";
            // 
            // lbl_helpConfig
            // 
            this.lbl_helpConfig.AutoSize = true;
            this.lbl_helpConfig.Font = new System.Drawing.Font("Microsoft Sans Serif", 19.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_helpConfig.ForeColor = System.Drawing.SystemColors.ControlLightLight;
            this.lbl_helpConfig.Location = new System.Drawing.Point(572, 168);
            this.lbl_helpConfig.Name = "lbl_helpConfig";
            this.lbl_helpConfig.Size = new System.Drawing.Size(271, 38);
            this.lbl_helpConfig.TabIndex = 24;
            this.lbl_helpConfig.Text = "Файл настроек:";
            // 
            // lbl_config
            // 
            this.lbl_config.AutoSize = true;
            this.lbl_config.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_config.ForeColor = System.Drawing.SystemColors.ButtonHighlight;
            this.lbl_config.Location = new System.Drawing.Point(855, 174);
            this.lbl_config.Name = "lbl_config";
            this.lbl_config.Size = new System.Drawing.Size(204, 32);
            this.lbl_config.TabIndex = 25;
            this.lbl_config.Text = "файл конфига";
            this.lbl_config.Click += new System.EventHandler(this.lbl_config_Click);
            // 
            // lbl_helpDrawRate
            // 
            this.lbl_helpDrawRate.AutoSize = true;
            this.lbl_helpDrawRate.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_helpDrawRate.ForeColor = System.Drawing.SystemColors.ControlLightLight;
            this.lbl_helpDrawRate.Location = new System.Drawing.Point(12, 218);
            this.lbl_helpDrawRate.Name = "lbl_helpDrawRate";
            this.lbl_helpDrawRate.Size = new System.Drawing.Size(369, 29);
            this.lbl_helpDrawRate.TabIndex = 21;
            this.lbl_helpDrawRate.Text = "Частота прорисовки разметки:\r\n";
            // 
            // chooseDrawRate
            // 
            this.chooseDrawRate.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.chooseDrawRate.Location = new System.Drawing.Point(395, 213);
            this.chooseDrawRate.Maximum = new decimal(new int[] {
            30,
            0,
            0,
            0});
            this.chooseDrawRate.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.chooseDrawRate.Name = "chooseDrawRate";
            this.chooseDrawRate.Size = new System.Drawing.Size(129, 38);
            this.chooseDrawRate.TabIndex = 22;
            this.chooseDrawRate.Value = new decimal(new int[] {
            20,
            0,
            0,
            0});
            this.chooseDrawRate.ValueChanged += new System.EventHandler(this.chooseDrawRate_ValueChanged);
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.BackColor = System.Drawing.SystemColors.Window;
            this.label3.Font = new System.Drawing.Font("Microsoft Sans Serif", 13.8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.label3.ForeColor = System.Drawing.SystemColors.ControlText;
            this.label3.Location = new System.Drawing.Point(458, 218);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(45, 29);
            this.label3.TabIndex = 23;
            this.label3.Text = "мс";
            // 
            // lbl_helpTranslateFileName
            // 
            this.lbl_helpTranslateFileName.AutoSize = true;
            this.lbl_helpTranslateFileName.Font = new System.Drawing.Font("Microsoft Sans Serif", 19.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_helpTranslateFileName.ForeColor = System.Drawing.SystemColors.ControlLightLight;
            this.lbl_helpTranslateFileName.Location = new System.Drawing.Point(572, 218);
            this.lbl_helpTranslateFileName.Name = "lbl_helpTranslateFileName";
            this.lbl_helpTranslateFileName.Size = new System.Drawing.Size(277, 38);
            this.lbl_helpTranslateFileName.TabIndex = 24;
            this.lbl_helpTranslateFileName.Text = "Файл перевода:";
            // 
            // lbl_translate
            // 
            this.lbl_translate.AutoSize = true;
            this.lbl_translate.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lbl_translate.ForeColor = System.Drawing.SystemColors.ButtonHighlight;
            this.lbl_translate.Location = new System.Drawing.Point(855, 218);
            this.lbl_translate.Name = "lbl_translate";
            this.lbl_translate.Size = new System.Drawing.Size(219, 32);
            this.lbl_translate.TabIndex = 26;
            this.lbl_translate.Text = "файл перевода";
            this.lbl_translate.Click += new System.EventHandler(this.lbl_translate_Click);
            // 
            // AdminPanelForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(36)))), ((int)(((byte)(36)))));
            this.ClientSize = new System.Drawing.Size(1158, 593);
            this.Controls.Add(this.lbl_translate);
            this.Controls.Add(this.lbl_config);
            this.Controls.Add(this.lbl_helpTranslateFileName);
            this.Controls.Add(this.lbl_helpConfig);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label9);
            this.Controls.Add(this.chooseDrawRate);
            this.Controls.Add(this.chooseModelCall);
            this.Controls.Add(this.lbl_helpDrawRate);
            this.Controls.Add(this.lbl_helpModelFreq);
            this.Controls.Add(this.chkAppendEmpty);
            this.Controls.Add(this.textBox3);
            this.Controls.Add(this.label13);
            this.Controls.Add(this.textBox2);
            this.Controls.Add(this.label12);
            this.Controls.Add(this.textBox1);
            this.Controls.Add(this.label11);
            this.Controls.Add(this.lbl_helpCreateModel);
            this.Controls.Add(this.lbl_logname);
            this.Controls.Add(this.lbl_filenameweights);
            this.Controls.Add(this.lbl_helpLog);
            this.Controls.Add(this.lbl_helpWeights);
            this.Controls.Add(this.label5);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.lbl_helpChangeModel);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.fullmodelPath);
            this.Controls.Add(this.comboBoxModels);
            this.Name = "AdminPanelForm";
            this.Text = " ";
            ((System.ComponentModel.ISupportInitialize)(this.chooseModelCall)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.chooseDrawRate)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ComboBox comboBoxModels;
        private System.Windows.Forms.Label fullmodelPath;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label lbl_helpChangeModel;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label lbl_helpWeights;
        private System.Windows.Forms.Label lbl_helpLog;
        private System.Windows.Forms.Label lbl_filenameweights;
        private System.Windows.Forms.Label lbl_logname;
        private System.Windows.Forms.Label lbl_helpCreateModel;
        private System.Windows.Forms.Label label11;
        private System.Windows.Forms.TextBox textBox1;
        private System.Windows.Forms.TextBox textBox2;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.TextBox textBox3;
        private System.Windows.Forms.Label label13;
        private System.Windows.Forms.CheckBox chkAppendEmpty;
        private System.Windows.Forms.Label lbl_helpModelFreq;
        private System.Windows.Forms.NumericUpDown chooseModelCall;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Label lbl_helpConfig;
        private System.Windows.Forms.Label lbl_config;
        private System.Windows.Forms.Label lbl_helpDrawRate;
        private System.Windows.Forms.NumericUpDown chooseDrawRate;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label lbl_helpTranslateFileName;
        private System.Windows.Forms.Label lbl_translate;
    }
}