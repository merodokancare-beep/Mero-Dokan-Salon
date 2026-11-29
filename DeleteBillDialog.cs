using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace MeroDokan
{
    public class DeleteBillDialog : Form
    {
        private string invoiceNumber;
        private int saleId = 0;
        private decimal grandTotal = 0;
        private decimal amountPaid = 0;
        private decimal cashAmount = 0;
        private decimal onlineAmount = 0;
        private string paymentMethod = "Cash";
        private DateTime saleDate = DateTime.Now;
        private int? customerId = null;
        private string customerName = "Walk-in Customer";
        private string itemsSummary = "";

        private TextBox txtAdminUser;
        private TextBox txtAdminPass;
        private TextBox txtReason;
        private Label lblError;
        private Button btnDeleteConfirm;
        private Button btnCancel;

        public DeleteBillDialog(string invoiceNo)
        {
            this.invoiceNumber = invoiceNo;
            LoadInvoiceDetails();
            InitializeComponent();
        }

        private void LoadInvoiceDetails()
        {
            DatabaseHelper.EnsureDeletedSalesAuditTable();

            try
            {
                using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    conn.Open();

                    // 1. Sales Header
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT s.Id, s.InvoiceNumber, s.SaleDate, s.CustomerId, s.GrandTotal, s.AmountPaid, 
                               s.PaymentMethod, ISNULL(s.CashAmount, 0) AS CashAmount, ISNULL(s.OnlineAmount, 0) AS OnlineAmount,
                               ISNULL(c.Name, 'Walk-in Customer') AS CustomerName
                        FROM Sales s
                        LEFT JOIN Customers c ON s.CustomerId = c.Id
                        WHERE s.InvoiceNumber = @inv", conn))
                    {
                        cmd.Parameters.AddWithValue("@inv", invoiceNumber);
                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                saleId = Convert.ToInt32(rdr["Id"]);
                                saleDate = Convert.ToDateTime(rdr["SaleDate"]);
                                customerId = rdr["CustomerId"] != DBNull.Value ? (int?)Convert.ToInt32(rdr["CustomerId"]) : null;
                                grandTotal = Convert.ToDecimal(rdr["GrandTotal"]);
                                amountPaid = Convert.ToDecimal(rdr["AmountPaid"]);
                                paymentMethod = rdr["PaymentMethod"]?.ToString() ?? "Cash";
                                cashAmount = Convert.ToDecimal(rdr["CashAmount"]);
                                onlineAmount = Convert.ToDecimal(rdr["OnlineAmount"]);
                                customerName = rdr["CustomerName"].ToString();
                            }
                        }
                    }

                    // 2. Build items summary for audit trail
                    if (saleId > 0)
                    {
                        using (SqlCommand cmdItems = new SqlCommand(@"
                            SELECT sd.ItemType, sd.Quantity, sd.UnitPrice, sd.Total,
                                   CASE WHEN sd.ItemType = 'Service' THEN ISNULL(srv.Name, 'Service') ELSE ISNULL(p.Name, 'Product') END AS ItemName,
                                   ISNULL(st.Name, '-') AS StaffName
                            FROM SaleDetails sd
                            LEFT JOIN Products p ON sd.ProductId = p.Id
                            LEFT JOIN Services srv ON sd.ServiceId = srv.Id
                            LEFT JOIN Staff st ON sd.StaffId = st.Id
                            WHERE sd.SaleId = @saleId", conn))
                        {
                            cmdItems.Parameters.AddWithValue("@saleId", saleId);
                            using (SqlDataReader rdr = cmdItems.ExecuteReader())
                            {
                                StringBuilder sb = new StringBuilder();
                                while (rdr.Read())
                                {
                                    string type = rdr["ItemType"].ToString();
                                    string name = rdr["ItemName"].ToString();
                                    int qty = Convert.ToInt32(rdr["Quantity"]);
                                    decimal total = Convert.ToDecimal(rdr["Total"]);
                                    string staff = rdr["StaffName"].ToString();

                                    if (sb.Length > 0) sb.Append(" | ");
                                    sb.Append($"[{type}] {name} x{qty} = Rs. {total:N2} (Stylist: {staff})");
                                }
                                itemsSummary = sb.ToString();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error retrieving invoice details: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InitializeComponent()
        {
            this.Text = $"Delete Invoice - {invoiceNumber}";
            this.Size = new Size(540, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Theme.Secondary;
            this.ForeColor = Theme.TextLight;
            this.Font = Theme.MainFont;

            // Header Banner
            Panel pnlHeader = new Panel();
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Size = new Size(540, 60);
            pnlHeader.BackColor = Theme.Primary;

            Label lblTitle = new Label();
            lblTitle.Text = "🗑️  Authorize & Delete Sale Invoice";
            lblTitle.Location = new Point(20, 10);
            lblTitle.AutoSize = true;
            Theme.StyleLabel(lblTitle, Theme.Danger, Theme.SubHeaderFont);
            pnlHeader.Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = "Requires Administrator credentials. Action is recorded in Audit Log.";
            lblSub.Location = new Point(22, 34);
            lblSub.AutoSize = true;
            Theme.StyleLabel(lblSub, Theme.TextMuted, Theme.SmallFont);
            pnlHeader.Controls.Add(lblSub);

            this.Controls.Add(pnlHeader);

            // Invoice Summary Card
            Panel pnlCard = Theme.CreateCard(484, 100);
            pnlCard.Location = new Point(20, 72);

            Label lblInvTitle = new Label();
            lblInvTitle.Text = $"INVOICE TO DELETE: {invoiceNumber}  •  {customerName}";
            lblInvTitle.Location = new Point(14, 10);
            lblInvTitle.AutoSize = true;
            Theme.StyleLabel(lblInvTitle, Theme.TextLight, Theme.BoldFont);
            pnlCard.Controls.Add(lblInvTitle);

            Label lblInvDetails = new Label();
            lblInvDetails.Text = $"Sale Date: {saleDate:dd-MM-yyyy HH:mm}   |   Bill Total: Rs. {grandTotal:N2}   |   Mode: {paymentMethod}";
            lblInvDetails.Location = new Point(14, 38);
            lblInvDetails.AutoSize = true;
            Theme.StyleLabel(lblInvDetails, Theme.Accent, Theme.MainFont);
            pnlCard.Controls.Add(lblInvDetails);

            Label lblWarning = new Label();
            lblWarning.Text = "⚠️ Reverses daily collection, restores stock & logs deletion for audit.";
            lblWarning.Location = new Point(14, 68);
            lblWarning.AutoSize = true;
            Theme.StyleLabel(lblWarning, Theme.Warning, Theme.SmallFont);
            pnlCard.Controls.Add(lblWarning);

            this.Controls.Add(pnlCard);

            // Reason for Deletion
            Label lblReason = new Label();
            lblReason.Text = "Mandatory Reason for Deletion * (Audit Trail)";
            lblReason.Location = new Point(20, 184);
            lblReason.AutoSize = true;
            Theme.StyleLabel(lblReason, Theme.TextLight, Theme.BoldFont);
            this.Controls.Add(lblReason);

            txtReason = new TextBox();
            txtReason.Location = new Point(20, 208);
            txtReason.Size = new Size(484, 50);
            txtReason.Multiline = true;
            Theme.StyleTextBox(txtReason);
            Win7Compat.SetPlaceholder(txtReason, "e.g. Wrong bill date recorded, duplicate entry, system mistake");
            this.Controls.Add(txtReason);

            // Admin Authorization
            Panel pnlAdmin = Theme.CreateCard(484, 130);
            pnlAdmin.Location = new Point(20, 272);

            Label lblAdminSec = new Label();
            lblAdminSec.Text = "🛡️ MANAGER / ADMIN AUTHORIZATION";
            lblAdminSec.Location = new Point(14, 10);
            lblAdminSec.AutoSize = true;
            Theme.StyleLabel(lblAdminSec, Theme.Info, Theme.BoldFont);
            pnlAdmin.Controls.Add(lblAdminSec);

            Label lblUser = new Label();
            lblUser.Text = "Admin Username *";
            lblUser.Location = new Point(14, 38);
            lblUser.AutoSize = true;
            Theme.StyleLabel(lblUser, Theme.TextMuted, Theme.SmallFont);
            pnlAdmin.Controls.Add(lblUser);

            txtAdminUser = new TextBox();
            txtAdminUser.Location = new Point(14, 58);
            txtAdminUser.Size = new Size(215, 26);
            Theme.StyleTextBox(txtAdminUser);
            pnlAdmin.Controls.Add(txtAdminUser);

            Label lblPass = new Label();
            lblPass.Text = "Admin Password *";
            lblPass.Location = new Point(255, 38);
            lblPass.AutoSize = true;
            Theme.StyleLabel(lblPass, Theme.TextMuted, Theme.SmallFont);
            pnlAdmin.Controls.Add(lblPass);

            txtAdminPass = new TextBox();
            txtAdminPass.Location = new Point(255, 58);
            txtAdminPass.Size = new Size(215, 26);
            txtAdminPass.UseSystemPasswordChar = true;
            Theme.StyleTextBox(txtAdminPass);
            pnlAdmin.Controls.Add(txtAdminPass);

            lblError = new Label();
            lblError.Location = new Point(14, 94);
            lblError.Size = new Size(456, 26);
            lblError.TextAlign = ContentAlignment.MiddleLeft;
            Theme.StyleLabel(lblError, Theme.Danger, Theme.BoldFont);
            pnlAdmin.Controls.Add(lblError);

            this.Controls.Add(pnlAdmin);

            // Action Buttons
            btnDeleteConfirm = new Button();
            btnDeleteConfirm.Text = "🗑️ Authorize & Delete Bill";
            btnDeleteConfirm.Size = new Size(220, 42);
            btnDeleteConfirm.Location = new Point(20, 420);
            Theme.StyleDangerButton(btnDeleteConfirm);
            btnDeleteConfirm.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            btnDeleteConfirm.Click += BtnDeleteConfirm_Click;
            this.Controls.Add(btnDeleteConfirm);

            btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Size = new Size(110, 42);
            btnCancel.Location = new Point(250, 420);
            Theme.StyleSecondaryButton(btnCancel);
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnDeleteConfirm;
            this.CancelButton = btnCancel;

            // Pre-fill admin username if current user is admin
            if (!string.IsNullOrEmpty(Session.Username) && (Session.Role == "Admin" || Session.Role == "Administrator" || Session.Role == "Owner" || Session.Role == "Manager"))
            {
                txtAdminUser.Text = Session.Username;
                this.ActiveControl = txtAdminPass;
            }
            else
            {
                this.ActiveControl = txtReason;
            }
        }

        private void BtnDeleteConfirm_Click(object sender, EventArgs e)
        {
            string reason = txtReason.Text.Trim();
            if (string.IsNullOrWhiteSpace(reason) || reason.Length < 4)
            {
                lblError.Text = "Please provide a valid deletion reason (min 4 characters).";
                txtReason.Focus();
                return;
            }

            string adminUser = txtAdminUser.Text.Trim();
            string adminPass = txtAdminPass.Text;

            if (string.IsNullOrEmpty(adminUser) || string.IsNullOrEmpty(adminPass))
            {
                lblError.Text = "Please enter both Admin username and password.";
                txtAdminPass.Focus();
                return;
            }

            string verifiedAdminUsername = "";

            try
            {
                string hashedInput = DatabaseHelper.HashPassword(adminPass);
                using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    conn.Open();

                    // Verify Admin credentials
                    using (SqlCommand cmdAuth = new SqlCommand(@"
                        SELECT Username 
                        FROM Users 
                        WHERE Username = @username 
                          AND PasswordHash = @password 
                          AND Role IN ('Admin', 'Administrator', 'Owner', 'Manager', 'SuperAdmin')", conn))
                    {
                        cmdAuth.Parameters.AddWithValue("@username", adminUser);
                        cmdAuth.Parameters.AddWithValue("@password", hashedInput);
                        object authRes = cmdAuth.ExecuteScalar();
                        if (authRes == null || authRes == DBNull.Value)
                        {
                            lblError.Text = "Invalid Admin credentials or insufficient permissions.";
                            txtAdminPass.SelectAll();
                            txtAdminPass.Focus();
                            return;
                        }
                        verifiedAdminUsername = authRes.ToString();
                    }

                    // Execute deletion with full audit logging in a single atomic transaction
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            // 1. Restore product inventory stock
                            using (SqlCommand cmdRestoreStock = new SqlCommand(@"
                                UPDATE p
                                SET p.Stock = p.Stock + sd.Quantity
                                FROM Products p
                                INNER JOIN SaleDetails sd ON p.Id = sd.ProductId
                                WHERE sd.SaleId = @saleId AND sd.ItemType = 'Product' AND sd.ProductId IS NOT NULL", conn, trans))
                            {
                                cmdRestoreStock.Parameters.AddWithValue("@saleId", saleId);
                                cmdRestoreStock.ExecuteNonQuery();
                            }

                            // 2. Insert record into DeletedSalesAudit log
                            using (SqlCommand cmdAudit = new SqlCommand(@"
                                INSERT INTO DeletedSalesAudit (
                                    SaleId, InvoiceNumber, SaleDate, CustomerId, CustomerName,
                                    GrandTotal, AmountPaid, PaymentMethod, CashAmount, OnlineAmount,
                                    DeletedDate, DeletedBy, AdminAuthorizedBy, Reason, ItemsSummary
                                )
                                VALUES (
                                    @saleId, @invNum, @saleDate, @custId, @custName,
                                    @grand, @paid, @payMethod, @cashAmt, @onlineAmt,
                                    GETDATE(), @deletedBy, @adminUser, @reason, @itemsSummary
                                )", conn, trans))
                            {
                                cmdAudit.Parameters.AddWithValue("@saleId", saleId);
                                cmdAudit.Parameters.AddWithValue("@invNum", invoiceNumber);
                                cmdAudit.Parameters.AddWithValue("@saleDate", saleDate);
                                cmdAudit.Parameters.AddWithValue("@custId", (object)customerId ?? DBNull.Value);
                                cmdAudit.Parameters.AddWithValue("@custName", customerName);
                                cmdAudit.Parameters.AddWithValue("@grand", grandTotal);
                                cmdAudit.Parameters.AddWithValue("@paid", amountPaid);
                                cmdAudit.Parameters.AddWithValue("@payMethod", paymentMethod);
                                cmdAudit.Parameters.AddWithValue("@cashAmt", cashAmount);
                                cmdAudit.Parameters.AddWithValue("@onlineAmt", onlineAmount);
                                cmdAudit.Parameters.AddWithValue("@deletedBy", !string.IsNullOrEmpty(Session.Username) ? Session.Username : "System");
                                cmdAudit.Parameters.AddWithValue("@adminUser", verifiedAdminUsername);
                                cmdAudit.Parameters.AddWithValue("@reason", reason);
                                cmdAudit.Parameters.AddWithValue("@itemsSummary", itemsSummary);
                                cmdAudit.ExecuteNonQuery();
                            }

                            // 3. Unlink from appointments
                            using (SqlCommand cmdUnlinkAppt = new SqlCommand(@"
                                UPDATE Appointments 
                                SET SaleId = NULL, Status = 'Completed' 
                                WHERE SaleId = @saleId", conn, trans))
                            {
                                cmdUnlinkAppt.Parameters.AddWithValue("@saleId", saleId);
                                cmdUnlinkAppt.ExecuteNonQuery();
                            }

                            // 4. Delete sales returns if any
                            using (SqlCommand cmdDelRet = new SqlCommand("DELETE FROM SalesReturns WHERE SaleId = @saleId", conn, trans))
                            {
                                cmdDelRet.Parameters.AddWithValue("@saleId", saleId);
                                cmdDelRet.ExecuteNonQuery();
                            }

                            // 5. Delete customer payments tied to this sale
                            using (SqlCommand cmdDelCustPay = new SqlCommand("DELETE FROM CustomerPayments WHERE SaleId = @saleId", conn, trans))
                            {
                                cmdDelCustPay.Parameters.AddWithValue("@saleId", saleId);
                                cmdDelCustPay.ExecuteNonQuery();
                            }

                            // 6. Delete line items
                            using (SqlCommand cmdDelDetails = new SqlCommand("DELETE FROM SaleDetails WHERE SaleId = @saleId", conn, trans))
                            {
                                cmdDelDetails.Parameters.AddWithValue("@saleId", saleId);
                                cmdDelDetails.ExecuteNonQuery();
                            }

                            // 7. Delete Sales record
                            using (SqlCommand cmdDelSale = new SqlCommand("DELETE FROM Sales WHERE Id = @saleId", conn, trans))
                            {
                                cmdDelSale.Parameters.AddWithValue("@saleId", saleId);
                                cmdDelSale.ExecuteNonQuery();
                            }

                            trans.Commit();

                            MessageBox.Show($"Invoice '{invoiceNumber}' has been permanently deleted.\n\n" +
                                            $"• Inventory stock has been restored.\n" +
                                            $"• Daily sales and cash/online register updated.\n" +
                                            $"• Deletion reason & admin audit log saved successfully.",
                                "Invoice Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            this.DialogResult = DialogResult.OK;
                            this.Close();
                        }
                        catch (Exception exTrans)
                        {
                            trans.Rollback();
                            lblError.Text = $"Deletion failed: {exTrans.Message}";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblError.Text = $"Database Error: {ex.Message}";
            }
        }
    }
}
