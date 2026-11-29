namespace _1.Pages
{
    partial class HelperPage
    {
        /// <summary> 
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary> 
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.txtSearch = new System.Windows.Forms.TextBox();
            this.btnSearch = new System.Windows.Forms.Button();
            this.btnOpenLog = new System.Windows.Forms.Button();
            this.btnOpenDb = new System.Windows.Forms.Button();
            this.btnCopyEnv = new System.Windows.Forms.Button();
            this.btnRefreshEnv = new System.Windows.Forms.Button();
            this.lblTip = new System.Windows.Forms.Label();
            this.labelTree = new System.Windows.Forms.Label();
            this.treeView1 = new System.Windows.Forms.TreeView();
            this.labelEnv = new System.Windows.Forms.Label();
            this.richEnv = new System.Windows.Forms.RichTextBox();
            this.richContent = new System.Windows.Forms.RichTextBox();
            this.SuspendLayout();
            // 
            // txtSearch
            // 
            this.txtSearch.Location = new System.Drawing.Point(14, 12);
            this.txtSearch.Name = "txtSearch";
            this.txtSearch.Size = new System.Drawing.Size(300, 28);
            this.txtSearch.TabIndex = 0;
            // 
            // btnSearch
            // 
            this.btnSearch.Location = new System.Drawing.Point(322, 8);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Size = new System.Drawing.Size(90, 38);
            this.btnSearch.TabIndex = 1;
            this.btnSearch.Text = "搜索";
            this.btnSearch.UseVisualStyleBackColor = true;
            // 
            // btnOpenLog
            // 
            this.btnOpenLog.Location = new System.Drawing.Point(422, 8);
            this.btnOpenLog.Name = "btnOpenLog";
            this.btnOpenLog.Size = new System.Drawing.Size(130, 38);
            this.btnOpenLog.TabIndex = 2;
            this.btnOpenLog.Text = "打开日志目录";
            this.btnOpenLog.UseVisualStyleBackColor = true;
            // 
            // btnOpenDb
            // 
            this.btnOpenDb.Location = new System.Drawing.Point(562, 8);
            this.btnOpenDb.Name = "btnOpenDb";
            this.btnOpenDb.Size = new System.Drawing.Size(130, 38);
            this.btnOpenDb.TabIndex = 3;
            this.btnOpenDb.Text = "打开程序目录";
            this.btnOpenDb.UseVisualStyleBackColor = true;
            // 
            // btnCopyEnv
            // 
            this.btnCopyEnv.Location = new System.Drawing.Point(702, 8);
            this.btnCopyEnv.Name = "btnCopyEnv";
            this.btnCopyEnv.Size = new System.Drawing.Size(140, 38);
            this.btnCopyEnv.TabIndex = 4;
            this.btnCopyEnv.Text = "复制环境信息";
            this.btnCopyEnv.UseVisualStyleBackColor = true;
            // 
            // btnRefreshEnv
            // 
            this.btnRefreshEnv.Location = new System.Drawing.Point(852, 8);
            this.btnRefreshEnv.Name = "btnRefreshEnv";
            this.btnRefreshEnv.Size = new System.Drawing.Size(140, 38);
            this.btnRefreshEnv.TabIndex = 5;
            this.btnRefreshEnv.Text = "刷新环境信息";
            this.btnRefreshEnv.UseVisualStyleBackColor = true;
            // 
            // lblTip
            // 
            this.lblTip.AutoSize = true;
            this.lblTip.ForeColor = System.Drawing.Color.DimGray;
            this.lblTip.Location = new System.Drawing.Point(1006, 18);
            this.lblTip.Name = "lblTip";
            this.lblTip.Size = new System.Drawing.Size(404, 18);
            this.lblTip.TabIndex = 6;
            this.lblTip.Text = "选择左侧目录查看说明，或在搜索框输入关键词定位章节";
            // 
            // labelTree
            // 
            this.labelTree.AutoSize = true;
            this.labelTree.Location = new System.Drawing.Point(14, 58);
            this.labelTree.Name = "labelTree";
            this.labelTree.Size = new System.Drawing.Size(80, 18);
            this.labelTree.TabIndex = 7;
            this.labelTree.Text = "功能目录";
            // 
            // treeView1
            // 
            this.treeView1.BackColor = System.Drawing.Color.White;
            this.treeView1.FullRowSelect = true;
            this.treeView1.HideSelection = false;
            this.treeView1.ItemHeight = 26;
            this.treeView1.Location = new System.Drawing.Point(14, 88);
            this.treeView1.Name = "treeView1";
            this.treeView1.ShowLines = false;
            this.treeView1.Size = new System.Drawing.Size(318, 420);
            this.treeView1.TabIndex = 8;
            // 
            // labelEnv
            // 
            this.labelEnv.AutoSize = true;
            this.labelEnv.Location = new System.Drawing.Point(14, 518);
            this.labelEnv.Name = "labelEnv";
            this.labelEnv.Size = new System.Drawing.Size(116, 18);
            this.labelEnv.TabIndex = 9;
            this.labelEnv.Text = "运行环境信息";
            // 
            // richEnv
            // 
            this.richEnv.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(248)))), ((int)(((byte)(248)))), ((int)(((byte)(248)))));
            this.richEnv.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.richEnv.Location = new System.Drawing.Point(14, 548);
            this.richEnv.Name = "richEnv";
            this.richEnv.ReadOnly = true;
            this.richEnv.Size = new System.Drawing.Size(318, 224);
            this.richEnv.TabIndex = 10;
            this.richEnv.Text = "";
            // 
            // richContent
            // 
            this.richContent.BackColor = System.Drawing.Color.White;
            this.richContent.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.richContent.Location = new System.Drawing.Point(348, 58);
            this.richContent.Name = "richContent";
            this.richContent.ReadOnly = true;
            this.richContent.Size = new System.Drawing.Size(1290, 716);
            this.richContent.TabIndex = 11;
            this.richContent.Text = "";
            // 
            // HelperPage
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 18F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.richContent);
            this.Controls.Add(this.richEnv);
            this.Controls.Add(this.labelEnv);
            this.Controls.Add(this.treeView1);
            this.Controls.Add(this.labelTree);
            this.Controls.Add(this.lblTip);
            this.Controls.Add(this.btnRefreshEnv);
            this.Controls.Add(this.btnCopyEnv);
            this.Controls.Add(this.btnOpenDb);
            this.Controls.Add(this.btnOpenLog);
            this.Controls.Add(this.btnSearch);
            this.Controls.Add(this.txtSearch);
            this.Name = "HelperPage";
            this.Size = new System.Drawing.Size(1650, 792);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TextBox txtSearch;
        private System.Windows.Forms.Button btnSearch;
        private System.Windows.Forms.Button btnOpenLog;
        private System.Windows.Forms.Button btnOpenDb;
        private System.Windows.Forms.Button btnCopyEnv;
        private System.Windows.Forms.Button btnRefreshEnv;
        private System.Windows.Forms.Label lblTip;
        private System.Windows.Forms.Label labelTree;
        private System.Windows.Forms.TreeView treeView1;
        private System.Windows.Forms.Label labelEnv;
        private System.Windows.Forms.RichTextBox richEnv;
        private System.Windows.Forms.RichTextBox richContent;
    }
}
