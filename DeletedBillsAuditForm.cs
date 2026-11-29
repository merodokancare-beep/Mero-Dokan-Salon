using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MeroDokan
{
    public class DeletedBillsAuditForm : Form
    {
        private DataGridView gridAudit;
        private DateTimePicker dtpFrom;
        private DateTimePicker dtpTo;
        private TextBox txtSearch;
        private Label lblSummary;

        public DeletedBillsAuditForm()
        {
            InitializeComponent();
            LoadAuditData();
        }

        private void InitializeComponent()
        {
            this.Text = "Deleted Bills Audit Register";
            this.Size = new Size(1100, 580);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = true;
            this.MinimizeBox = false;
            this.BackColor = Theme.Secondary;
            this.ForeColor = Theme.TextLight;
            this.Font = Theme.MainFont;

            // Top Header
            Panel pnlHeader = new Panel();
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Size = new Size(this.ClientSize.Width, 60);
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.BackColor = Theme.Primary;

            Label lblTitle = new Label();
            lblTitle.Text = "🛡️  Deleted Bills & Invoices Audit Register";
            lblTitle.Location = new Point(20, 10);
            lblTitle.AutoSize = true;
            Theme.StyleLabel(lblTitle, Theme.TextLight, Theme.SubHeaderFont);
            pnlHeader.Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = "Comprehensive immutable audit trail of all deleted sales invoices, reasons, and authorizing managers.";
            lblSub.Location = new Point(22, 34);
            lblSub.AutoSize = true;
            Theme.StyleLabel(lblSub, Theme.TextMuted, Theme.SmallFont);
            pnlHeader.Controls.Add(lblSub);

            this.Controls.Add(pnlHeader);

            // Filter Bar
            FlowLayoutPanel pnlFilters = new FlowLayoutPanel();
            pnlFilters.Location = new Point(20, 70);
            pnlFilters.Size = new Size(this.ClientSize.Width - 40, 42);
            pnlFilters.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            pnlFilters.WrapContents = false;
            pnlFilters.BackColor = Color.Transparent;

            Label lblFrom = new Label();
            lblFrom.Text = "From:";
            lblFrom.Margin = new Padding(2, 6, 2, 2);
            lblFrom.AutoSize = true;
            Theme.StyleLabel(lblFrom, Theme.TextDark, Theme.BoldFont);
            pnlFilters.Controls.Add(lblFrom);

            dtpFrom = new DateTimePicker();
            dtpFrom.Format = DateTimePickerFormat.Short;
            dtpFrom.Size = new Size(100, 26);
            dtpFrom.Value = DateTime.Now.AddMonths(-1);
            dtpFrom.Margin = new Padding(2, 2, 8, 2);
            pnlFilters.Controls.Add(dtpFrom);

            Label lblTo = new Label();
            lblTo.Text = "To:";
            lblTo.Margin = new Padding(2, 6, 2, 2);
            lblTo.AutoSize = true;
            Theme.StyleLabel(lblTo, Theme.TextDark, Theme.BoldFont);
            pnlFilters.Controls.Add(lblTo);

            dtpTo = new DateTimePicker();
            dtpTo.Format = DateTimePickerFormat.Short;
            dtpTo.Size = new Size(100, 26);
            dtpTo.Value = DateTime.Now;
            dtpTo.Margin = new Padding(2, 2, 8, 2);
            pnlFilters.Controls.Add(dtpTo);

            Button btnFilter = new Button();
            btnFilter.Text = "🔍 Filter";
            btnFilter.Size = new Size(80, 28);
            btnFilter.Margin = new Padding(2, 2, 6, 2);
            Theme.StylePrimaryButton(btnFilter);
            btnFilter.Click += (s, e) => LoadAuditData();
            pnlFilters.Controls.Add(btnFilter);

            Button btnExport = new Button();
            btnExport.Text = "📊 Export Excel";
            btnExport.Size = new Size(115, 28);
            btnExport.Margin = new Padding(2, 2, 8, 2);
            Theme.StyleSuccessButton(btnExport);
            btnExport.Click += BtnExport_Click;
            pnlFilters.Controls.Add(btnExport);

            Panel pnlSearch = new Panel();
            pnlSearch.Size = new Size(200, 28);
            pnlSearch.Margin = new Padding(2, 2, 2, 2);
            pnlSearch.BackColor = Theme.Primary;
            pnlSearch.BorderStyle = BorderStyle.FixedSingle;

            txtSearch = new TextBox();
            txtSearch.BorderStyle = BorderStyle.None;
            txtSearch.BackColor = Theme.Primary;
            txtSearch.ForeColor = Theme.TextWhite;
            txtSearch.Font = new Font("Segoe UI", 9.5F);
            Win7Compat.SetPlaceholder(txtSearch, "Search audit log...");
            txtSearch.Dock = DockStyle.Fill;
            txtSearch.TextChanged += (s, e) => LoadAuditData();
            pnlSearch.Controls.Add(txtSearch);
            pnlFilters.Controls.Add(pnlSearch);

            this.Controls.Add(pnlFilters);

            // GridView
            gridAudit = new DataGridView();
            gridAudit.Location = new Point(20, 120);
            gridAudit.Size = new Size(this.ClientSize.Width - 40, 360);
            gridAudit.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            Theme.StyleGrid(gridAudit);
            this.Controls.Add(gridAudit);

            // Summary Bar
            lblSummary = new Label();
            lblSummary.Location = new Point(20, 495);
            lblSummary.Size = new Size(this.ClientSize.Width - 40, 30);
            lblSummary.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lblSummary.TextAlign = ContentAlignment.MiddleRight;
            Theme.StyleLabel(lblSummary, Theme.Accent, Theme.BoldFont);
            this.Controls.Add(lblSummary);
        }

        private void LoadAuditData()
        {
            DatabaseHelper.EnsureDeletedSalesAuditTable();

            try
            {
                using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    conn.Open();
                    string search = "%" + (txtSearch.Text.Trim()) + "%";
                    string sql = @"
                        SELECT 
                            DeletedDate AS [Deleted Date],
                            InvoiceNumber AS [Invoice No],
                            SaleDate AS [Sale Date],
                            ISNULL(CustomerName, 'Walk-in Customer') AS [Customer],
                            GrandTotal AS [Grand Total],
                            AmountPaid AS [Paid Amount],
                            PaymentMethod AS [Pay Mode],
                            DeletedBy AS [Deleted By],
                            AdminAuthorizedBy AS [Admin Authorized By],
                            Reason AS [Reason for Deletion],
                            ItemsSummary AS [Items Breakdown]
                        FROM DeletedSalesAudit
                        WHERE CAST(DeletedDate AS DATE) BETWEEN @from AND @to
                          AND (InvoiceNumber LIKE @q OR CustomerName LIKE @q OR Reason LIKE @q OR AdminAuthorizedBy LIKE @q)
                        ORDER BY DeletedDate DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@from", dtpFrom.Value.Date);
                        cmd.Parameters.AddWithValue("@to", dtpTo.Value.Date);
                        cmd.Parameters.AddWithValue("@q", search);

                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);
                            gridAudit.DataSource = dt;

                            if (gridAudit.Columns["Grand Total"] != null) gridAudit.Columns["Grand Total"].DefaultCellStyle.Format = "N2";
                            if (gridAudit.Columns["Paid Amount"] != null) gridAudit.Columns["Paid Amount"].DefaultCellStyle.Format = "N2";
                            if (gridAudit.Columns["Deleted Date"] != null) gridAudit.Columns["Deleted Date"].DefaultCellStyle.Format = "dd-MM-yyyy HH:mm";
                            if (gridAudit.Columns["Sale Date"] != null) gridAudit.Columns["Sale Date"].DefaultCellStyle.Format = "dd-MM-yyyy HH:mm";

                            decimal totalDeletedValue = 0;
                            foreach (DataRow r in dt.Rows)
                            {
                                totalDeletedValue += Convert.ToDecimal(r["Grand Total"]);
                            }

                            lblSummary.Text = $"Total Deleted Invoices: {dt.Rows.Count}   •   Total Value Reversal: Rs. {totalDeletedValue:N2}";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading audit records: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (gridAudit.Rows.Count == 0)
            {
                MessageBox.Show("No deleted invoice audit records to export.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Filter = "CSV File (*.csv)|*.csv";
                sfd.FileName = $"Deleted_Bills_Audit_{DateTime.Now:yyyyMMdd_HHmm}.csv";
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < gridAudit.Columns.Count; i++)
                    {
                        sb.Append("\"" + gridAudit.Columns[i].HeaderText.Replace("\"", "\"\"") + "\"");
                        if (i < gridAudit.Columns.Count - 1) sb.Append(",");
                    }
                    sb.AppendLine();

                    foreach (DataGridViewRow row in gridAudit.Rows)
                    {
                        if (row.IsNewRow) continue;
                        for (int i = 0; i < gridAudit.Columns.Count; i++)
                        {
                            string val = row.Cells[i].Value?.ToString() ?? "";
                            sb.Append("\"" + val.Replace("\"", "\"\"") + "\"");
                            if (i < gridAudit.Columns.Count - 1) sb.Append(",");
                        }
                        sb.AppendLine();
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Deleted bills audit log exported successfully!", "Exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export error: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
