using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using System.Data.SqlClient;

namespace MeroDokan
{
    public class EditSalePaymentForm : Form
    {
        private int saleId = 0;
        private string invoiceNumber = "";
        private decimal grandTotal = 0;
        private decimal amountPaid = 0;
        private decimal dueAmount = 0;
        private string currentPaymentMethod = "Cash";
        private decimal currentCashAmount = 0;
        private decimal currentOnlineAmount = 0;
        private string customerName = "";
        private DateTime saleDate = DateTime.Now;

        private string selectedMode = "Cash";
        private Button btnModeCash;
        private Button btnModeUPI;
        private Button btnModeCard;
        private Button btnModeSplit;

        private TextBox txtInvoiceNumber;
        private Button btnFixPrefix;
        private DateTimePicker dtpSaleDate;
        private TextBox txtCashAmount;
        private TextBox txtOnlineAmount;
        private Label lblSplitValidation;
        private TextBox txtRemarks;
        private bool isSyncingAmounts = false;
        private bool isSyncingInvoicePrefix = false;

        public EditSalePaymentForm(string invoiceNo)
        {
            this.invoiceNumber = invoiceNo;
            LoadSaleData();
            InitializeComponent();
        }

        public EditSalePaymentForm(int id)
        {
            this.saleId = id;
            LoadSaleData();
            InitializeComponent();
        }

        private void LoadSaleData()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT s.Id, s.InvoiceNumber, s.SaleDate, s.GrandTotal, s.AmountPaid, s.DueAmount,
                               s.PaymentMethod, ISNULL(s.CashAmount, 0) AS CashAmount, ISNULL(s.OnlineAmount, 0) AS OnlineAmount,
                               ISNULL(c.Name, 'Walk-in Customer') AS CustomerName
                        FROM Sales s
                        LEFT JOIN Customers c ON s.CustomerId = c.Id
                        WHERE " + (saleId > 0 ? "s.Id = @id" : "s.InvoiceNumber = @inv");

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        if (saleId > 0) cmd.Parameters.AddWithValue("@id", saleId);
                        else cmd.Parameters.AddWithValue("@inv", invoiceNumber);

                        using (SqlDataReader rdr = cmd.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                saleId = Convert.ToInt32(rdr["Id"]);
                                invoiceNumber = rdr["InvoiceNumber"].ToString();
                                saleDate = Convert.ToDateTime(rdr["SaleDate"]);
                                grandTotal = Convert.ToDecimal(rdr["GrandTotal"]);
                                amountPaid = Convert.ToDecimal(rdr["AmountPaid"]);
                                dueAmount = Convert.ToDecimal(rdr["DueAmount"]);
                                currentPaymentMethod = rdr["PaymentMethod"]?.ToString() ?? "Cash";
                                currentCashAmount = Convert.ToDecimal(rdr["CashAmount"]);
                                currentOnlineAmount = Convert.ToDecimal(rdr["OnlineAmount"]);
                                customerName = rdr["CustomerName"].ToString();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load invoice details: {ex.Message}", "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InitializeComponent()
        {
            this.Text = $"Edit Sale Details - {invoiceNumber}";
            this.Size = new Size(600, 650);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Theme.Secondary;
            this.ForeColor = Theme.TextLight;
            this.Font = Theme.MainFont;

            // 1. Header Banner
            Panel pnlHeader = new Panel();
            pnlHeader.Location = new Point(0, 0);
            pnlHeader.Size = new Size(600, 65);
            pnlHeader.BackColor = Theme.Primary;

            Label lblHeaderTitle = new Label();
            lblHeaderTitle.Text = "✏️  Edit Sale Details & Payment";
            lblHeaderTitle.Location = new Point(20, 12);
            lblHeaderTitle.AutoSize = true;
            Theme.StyleLabel(lblHeaderTitle, Theme.TextLight, Theme.SubHeaderFont);
            pnlHeader.Controls.Add(lblHeaderTitle);

            Label lblHeaderSub = new Label();
            lblHeaderSub.Text = "Correct invoice number, sale date, or payment mode without voiding the bill.";
            lblHeaderSub.Location = new Point(22, 38);
            lblHeaderSub.AutoSize = true;
            Theme.StyleLabel(lblHeaderSub, Theme.TextMuted, Theme.SmallFont);
            pnlHeader.Controls.Add(lblHeaderSub);

            this.Controls.Add(pnlHeader);

            // 2. Invoice Info Card
            Panel pnlInfo = Theme.CreateCard(544, 155);
            pnlInfo.Location = new Point(20, 78);

            Label lblCardCustomer = new Label();
            lblCardCustomer.Text = $"👤 {customerName}";
            lblCardCustomer.Location = new Point(14, 10);
            lblCardCustomer.AutoSize = true;
            Theme.StyleLabel(lblCardCustomer, Theme.Accent, Theme.BoldFont);
            pnlInfo.Controls.Add(lblCardCustomer);

            Label lblBillInfo = new Label();
            lblBillInfo.Text = $"Total: Rs. {grandTotal:N2}  |  Paid: Rs. {amountPaid:N2}" + (dueAmount > 0 ? $"  |  Due: Rs. {dueAmount:N2}" : "");
            lblBillInfo.Location = new Point(280, 10);
            lblBillInfo.AutoSize = true;
            Theme.StyleLabel(lblBillInfo, Theme.Success, Theme.BoldFont);
            pnlInfo.Controls.Add(lblBillInfo);

            // Row 2: Invoice Number & Match Date Prefix button
            Label lblInvLabel = new Label();
            lblInvLabel.Text = "Invoice No:";
            lblInvLabel.Location = new Point(14, 40);
            lblInvLabel.AutoSize = true;
            Theme.StyleLabel(lblInvLabel, Theme.TextLight, Theme.BoldFont);
            pnlInfo.Controls.Add(lblInvLabel);

            txtInvoiceNumber = new TextBox();
            txtInvoiceNumber.Location = new Point(135, 36);
            txtInvoiceNumber.Size = new Size(180, 26);
            txtInvoiceNumber.Text = invoiceNumber;
            txtInvoiceNumber.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            Theme.StyleTextBox(txtInvoiceNumber);
            pnlInfo.Controls.Add(txtInvoiceNumber);

            btnFixPrefix = new Button();
            btnFixPrefix.Text = "🔄 Match Date";
            btnFixPrefix.Location = new Point(325, 36);
            btnFixPrefix.Size = new Size(125, 26);
            btnFixPrefix.Cursor = Cursors.Hand;
            Theme.StyleSecondaryButton(btnFixPrefix);
            btnFixPrefix.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnFixPrefix.Click += (s, e) => SyncInvoiceDayPrefix(true);
            pnlInfo.Controls.Add(btnFixPrefix);

            // Row 3: Sale Date & Time + Current Mode
            Label lblDateLabel = new Label();
            lblDateLabel.Text = "Sale Date & Time:";
            lblDateLabel.Location = new Point(14, 76);
            lblDateLabel.AutoSize = true;
            Theme.StyleLabel(lblDateLabel, Theme.TextLight, Theme.MainFont);
            pnlInfo.Controls.Add(lblDateLabel);

            dtpSaleDate = new DateTimePicker();
            dtpSaleDate.Location = new Point(135, 72);
            dtpSaleDate.Size = new Size(160, 26);
            dtpSaleDate.Format = DateTimePickerFormat.Custom;
            dtpSaleDate.CustomFormat = "dd-MM-yyyy HH:mm";
            dtpSaleDate.Value = saleDate;
            dtpSaleDate.ValueChanged += (s, e) => SyncInvoiceDayPrefix(false);
            pnlInfo.Controls.Add(dtpSaleDate);

            Label lblCurrentMode = new Label();
            string currBreakdown = (currentPaymentMethod == "Split" || (currentCashAmount > 0 && currentOnlineAmount > 0))
                ? $"Split ({currentCashAmount:N0}C / {currentOnlineAmount:N0}O)"
                : currentPaymentMethod;
            lblCurrentMode.Text = $"Mode: {currBreakdown}";
            lblCurrentMode.Location = new Point(310, 76);
            lblCurrentMode.AutoSize = true;
            Theme.StyleLabel(lblCurrentMode, Theme.Info, Theme.BoldFont);
            pnlInfo.Controls.Add(lblCurrentMode);

            // Row 4: Hint
            Label lblDateHint = new Label();
            lblDateHint.Text = "💡 Tip: Edit invoice number (e.g. 29/ to 27/) or click 'Match Date' to sync day prefix.";
            lblDateHint.Location = new Point(14, 115);
            lblDateHint.AutoSize = true;
            Theme.StyleLabel(lblDateHint, Theme.TextMuted, Theme.SmallFont);
            pnlInfo.Controls.Add(lblDateHint);

            this.Controls.Add(pnlInfo);

            // 3. Payment Method Selection Section
            Label lblSelectMode = new Label();
            lblSelectMode.Text = "SELECT PAYMENT MODE:";
            lblSelectMode.Location = new Point(20, 248);
            lblSelectMode.AutoSize = true;
            Theme.StyleLabel(lblSelectMode, Theme.TextDark, Theme.BoldFont);
            this.Controls.Add(lblSelectMode);

            FlowLayoutPanel pnlTiles = new FlowLayoutPanel();
            pnlTiles.Location = new Point(20, 272);
            pnlTiles.Size = new Size(544, 52);
            pnlTiles.WrapContents = false;
            pnlTiles.BackColor = Color.Transparent;

            btnModeCash = CreateModeButton("💵 Cash", "Cash", 126);
            btnModeUPI = CreateModeButton("📱 QR Pay / UPI", "QR Pay / UPI", 138);
            btnModeCard = CreateModeButton("💳 Card", "Card", 126);
            btnModeSplit = CreateModeButton("🔀 Split", "Split", 126);

            pnlTiles.Controls.Add(btnModeCash);
            pnlTiles.Controls.Add(btnModeUPI);
            pnlTiles.Controls.Add(btnModeCard);
            pnlTiles.Controls.Add(btnModeSplit);
            this.Controls.Add(pnlTiles);

            // 4. Amount Breakup Panel
            Panel pnlAmounts = Theme.CreateCard(544, 115);
            pnlAmounts.Location = new Point(20, 334);

            Label lblCashTitle = new Label();
            lblCashTitle.Text = "💵 Cash Portion (Rs.):";
            lblCashTitle.Location = new Point(20, 15);
            lblCashTitle.AutoSize = true;
            Theme.StyleLabel(lblCashTitle, Theme.TextLight, Theme.BoldFont);
            pnlAmounts.Controls.Add(lblCashTitle);

            txtCashAmount = new TextBox();
            txtCashAmount.Location = new Point(20, 38);
            txtCashAmount.Size = new Size(230, 28);
            txtCashAmount.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            Theme.StyleTextBox(txtCashAmount);
            txtCashAmount.TextChanged += TxtCashAmount_TextChanged;
            pnlAmounts.Controls.Add(txtCashAmount);

            Label lblOnlineTitle = new Label();
            lblOnlineTitle.Text = "📱 Online / UPI / Card Portion (Rs.):";
            lblOnlineTitle.Location = new Point(280, 15);
            lblOnlineTitle.AutoSize = true;
            Theme.StyleLabel(lblOnlineTitle, Theme.TextLight, Theme.BoldFont);
            pnlAmounts.Controls.Add(lblOnlineTitle);

            txtOnlineAmount = new TextBox();
            txtOnlineAmount.Location = new Point(280, 38);
            txtOnlineAmount.Size = new Size(230, 28);
            txtOnlineAmount.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            Theme.StyleTextBox(txtOnlineAmount);
            txtOnlineAmount.TextChanged += TxtOnlineAmount_TextChanged;
            pnlAmounts.Controls.Add(txtOnlineAmount);

            lblSplitValidation = new Label();
            lblSplitValidation.Location = new Point(20, 78);
            lblSplitValidation.Size = new Size(500, 25);
            lblSplitValidation.TextAlign = ContentAlignment.MiddleLeft;
            Theme.StyleLabel(lblSplitValidation, Theme.Success, Theme.BoldFont);
            pnlAmounts.Controls.Add(lblSplitValidation);

            this.Controls.Add(pnlAmounts);

            // 5. Remarks Field
            Label lblRemarks = new Label();
            lblRemarks.Text = "Optional Reason / Remarks:";
            lblRemarks.Location = new Point(20, 460);
            lblRemarks.AutoSize = true;
            Theme.StyleLabel(lblRemarks, Theme.TextMuted, Theme.SmallFont);
            this.Controls.Add(lblRemarks);

            txtRemarks = new TextBox();
            txtRemarks.Location = new Point(20, 482);
            txtRemarks.Size = new Size(544, 26);
            Theme.StyleTextBox(txtRemarks);
            Win7Compat.SetPlaceholder(txtRemarks, "e.g. Customer paid via GooglePay UPI instead of Cash");
            this.Controls.Add(txtRemarks);

            // 6. Action Buttons Bar
            Panel pnlActions = new Panel();
            pnlActions.Location = new Point(20, 524);
            pnlActions.Size = new Size(544, 46);
            pnlActions.BackColor = Color.Transparent;

            Button btnSave = new Button();
            btnSave.Text = "💾 Save Changes";
            btnSave.Size = new Size(160, 42);
            btnSave.Location = new Point(0, 2);
            Theme.StylePrimaryButton(btnSave);
            btnSave.Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold);
            btnSave.Click += BtnSave_Click;
            pnlActions.Controls.Add(btnSave);

            Button btnFullEdit = new Button();
            btnFullEdit.Text = "📝 Full Edit Bill";
            btnFullEdit.Size = new Size(130, 42);
            btnFullEdit.Location = new Point(168, 2);
            Theme.StyleSecondaryButton(btnFullEdit);
            btnFullEdit.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            btnFullEdit.Click += BtnFullEdit_Click;
            pnlActions.Controls.Add(btnFullEdit);

            Button btnDeleteBill = new Button();
            btnDeleteBill.Text = "🗑️ Delete Bill";
            btnDeleteBill.Size = new Size(130, 42);
            btnDeleteBill.Location = new Point(306, 2);
            Theme.StyleDangerButton(btnDeleteBill);
            btnDeleteBill.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            btnDeleteBill.Click += BtnDeleteBill_Click;
            pnlActions.Controls.Add(btnDeleteBill);

            Button btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Size = new Size(95, 42);
            btnCancel.Location = new Point(444, 2);
            Theme.StyleSecondaryButton(btnCancel);
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            pnlActions.Controls.Add(btnCancel);

            this.Controls.Add(pnlActions);

            // Initialize mode selection based on current bill
            string initMode = currentPaymentMethod;
            if (initMode == "Split" || (currentCashAmount > 0 && currentOnlineAmount > 0))
            {
                SelectPaymentMode("Split");
                txtCashAmount.Text = currentCashAmount.ToString("0.##");
                txtOnlineAmount.Text = currentOnlineAmount.ToString("0.##");
            }
            else if (initMode.IndexOf("UPI", StringComparison.OrdinalIgnoreCase) >= 0 || initMode.IndexOf("QR", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                SelectPaymentMode("QR Pay / UPI");
            }
            else if (initMode.IndexOf("Card", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                SelectPaymentMode("Card");
            }
            else
            {
                SelectPaymentMode("Cash");
            }
        }

        private Button CreateModeButton(string text, string mode, int width)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Size = new Size(width, 44);
            btn.Margin = new Padding(0, 0, 8, 0);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Theme.CardBorder;
            btn.BackColor = Theme.CardBg;
            btn.ForeColor = Theme.TextLight;
            btn.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            btn.Click += (s, e) => SelectPaymentMode(mode);
            return btn;
        }

        private void SelectPaymentMode(string mode)
        {
            selectedMode = mode;

            UpdateButtonState(btnModeCash, mode == "Cash");
            UpdateButtonState(btnModeUPI, mode == "QR Pay / UPI");
            UpdateButtonState(btnModeCard, mode == "Card");
            UpdateButtonState(btnModeSplit, mode == "Split");

            isSyncingAmounts = true;
            try
            {
                if (mode == "Cash")
                {
                    txtCashAmount.Text = amountPaid.ToString("0.##");
                    txtOnlineAmount.Text = "0.00";
                    txtCashAmount.ReadOnly = true;
                    txtOnlineAmount.ReadOnly = true;
                    txtCashAmount.BackColor = Theme.InputBg;
                    txtOnlineAmount.BackColor = Theme.InputBg;
                    lblSplitValidation.Text = $"✓ Entire payment of Rs. {amountPaid:N2} will be recorded as CASH.";
                    lblSplitValidation.ForeColor = Theme.Success;
                }
                else if (mode == "QR Pay / UPI")
                {
                    txtCashAmount.Text = "0.00";
                    txtOnlineAmount.Text = amountPaid.ToString("0.##");
                    txtCashAmount.ReadOnly = true;
                    txtOnlineAmount.ReadOnly = true;
                    txtCashAmount.BackColor = Theme.InputBg;
                    txtOnlineAmount.BackColor = Theme.InputBg;
                    lblSplitValidation.Text = $"✓ Entire payment of Rs. {amountPaid:N2} will be recorded as ONLINE (QR Pay / UPI).";
                    lblSplitValidation.ForeColor = Theme.UPIColor;
                }
                else if (mode == "Card")
                {
                    txtCashAmount.Text = "0.00";
                    txtOnlineAmount.Text = amountPaid.ToString("0.##");
                    txtCashAmount.ReadOnly = true;
                    txtOnlineAmount.ReadOnly = true;
                    txtCashAmount.BackColor = Theme.InputBg;
                    txtOnlineAmount.BackColor = Theme.InputBg;
                    lblSplitValidation.Text = $"✓ Entire payment of Rs. {amountPaid:N2} will be recorded as CARD payment.";
                    lblSplitValidation.ForeColor = Theme.Info;
                }
                else // Split
                {
                    txtCashAmount.ReadOnly = false;
                    txtOnlineAmount.ReadOnly = false;
                    txtCashAmount.BackColor = Theme.Primary;
                    txtOnlineAmount.BackColor = Theme.Primary;

                    decimal c = 0;
                    if (decimal.TryParse(txtCashAmount.Text.Trim(), out c) && c > 0 && c <= amountPaid)
                    {
                        txtOnlineAmount.Text = (amountPaid - c).ToString("0.##");
                    }
                    else
                    {
                        txtCashAmount.Text = (amountPaid / 2m).ToString("0.##");
                        txtOnlineAmount.Text = (amountPaid - (amountPaid / 2m)).ToString("0.##");
                    }
                    ValidateSplitAmounts();
                }
            }
            finally
            {
                isSyncingAmounts = false;
            }
        }

        private void UpdateButtonState(Button btn, bool isSelected)
        {
            if (btn == null) return;
            if (isSelected)
            {
                btn.BackColor = Theme.Accent;
                btn.ForeColor = Theme.TextWhite;
                btn.FlatAppearance.BorderColor = Theme.Accent;
                btn.FlatAppearance.BorderSize = 2;
            }
            else
            {
                btn.BackColor = Theme.CardBg;
                btn.ForeColor = Theme.TextLight;
                btn.FlatAppearance.BorderColor = Theme.CardBorder;
                btn.FlatAppearance.BorderSize = 1;
            }
        }

        private void TxtCashAmount_TextChanged(object sender, EventArgs e)
        {
            if (isSyncingAmounts || selectedMode != "Split") return;
            isSyncingAmounts = true;
            try
            {
                decimal cash;
                if (decimal.TryParse(txtCashAmount.Text.Trim(), out cash))
                {
                    decimal online = Math.Max(0, amountPaid - cash);
                    txtOnlineAmount.Text = online.ToString("0.##");
                }
                ValidateSplitAmounts();
            }
            finally
            {
                isSyncingAmounts = false;
            }
        }

        private void TxtOnlineAmount_TextChanged(object sender, EventArgs e)
        {
            if (isSyncingAmounts || selectedMode != "Split") return;
            isSyncingAmounts = true;
            try
            {
                decimal online;
                if (decimal.TryParse(txtOnlineAmount.Text.Trim(), out online))
                {
                    decimal cash = Math.Max(0, amountPaid - online);
                    txtCashAmount.Text = cash.ToString("0.##");
                }
                ValidateSplitAmounts();
            }
            finally
            {
                isSyncingAmounts = false;
            }
        }

        private bool ValidateSplitAmounts()
        {
            decimal cash = 0, online = 0;
            decimal.TryParse(txtCashAmount.Text.Trim(), out cash);
            decimal.TryParse(txtOnlineAmount.Text.Trim(), out online);

            decimal sum = cash + online;
            if (Math.Abs(sum - amountPaid) <= 0.05m)
            {
                lblSplitValidation.Text = $"✓ Split Matches: Cash Rs. {cash:N2} + Online Rs. {online:N2} = Rs. {amountPaid:N2}";
                lblSplitValidation.ForeColor = Theme.Success;
                return true;
            }
            else
            {
                lblSplitValidation.Text = $"⚠️ Split sum (Rs. {sum:N2}) must equal total paid (Rs. {amountPaid:N2})";
                lblSplitValidation.ForeColor = Theme.Danger;
                return false;
            }
        }

        private void SyncInvoiceDayPrefix(bool force)
        {
            if (isSyncingInvoicePrefix || txtInvoiceNumber == null || dtpSaleDate == null) return;
            isSyncingInvoicePrefix = true;
            try
            {
                string inv = txtInvoiceNumber.Text.Trim();
                if (string.IsNullOrEmpty(inv)) return;

                string targetDay = dtpSaleDate.Value.ToString("dd");
                int firstSlash = inv.IndexOf('/');
                if (firstSlash > 0)
                {
                    string currentPrefix = inv.Substring(0, firstSlash);
                    if (force || (currentPrefix.Length <= 2 && int.TryParse(currentPrefix, out int _)))
                    {
                        txtInvoiceNumber.Text = targetDay + inv.Substring(firstSlash);
                    }
                }
                else if (force)
                {
                    txtInvoiceNumber.Text = targetDay + "/" + inv;
                }
            }
            finally
            {
                isSyncingInvoicePrefix = false;
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            string newInvoiceNum = txtInvoiceNumber != null ? txtInvoiceNumber.Text.Trim() : invoiceNumber;
            if (string.IsNullOrWhiteSpace(newInvoiceNum))
            {
                MessageBox.Show("Invoice Number cannot be empty.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (txtInvoiceNumber != null) txtInvoiceNumber.Focus();
                return;
            }

            decimal finalCash = 0;
            decimal finalOnline = 0;

            if (selectedMode == "Cash")
            {
                finalCash = amountPaid;
                finalOnline = 0;
            }
            else if (selectedMode == "QR Pay / UPI" || selectedMode == "Card")
            {
                finalCash = 0;
                finalOnline = amountPaid;
            }
            else if (selectedMode == "Split")
            {
                if (!ValidateSplitAmounts())
                {
                    MessageBox.Show("Please ensure the sum of Cash and Online amounts matches the total paid amount.", "Split Mismatch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                decimal.TryParse(txtCashAmount.Text.Trim(), out finalCash);
                decimal.TryParse(txtOnlineAmount.Text.Trim(), out finalOnline);
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(DatabaseHelper.ConnectionString))
                {
                    conn.Open();

                    // Check for duplicate invoice number if changed
                    if (!string.Equals(newInvoiceNum, invoiceNumber, StringComparison.OrdinalIgnoreCase))
                    {
                        using (SqlCommand checkCmd = new SqlCommand("SELECT COUNT(1) FROM Sales WHERE InvoiceNumber = @inv AND Id != @id", conn))
                        {
                            checkCmd.Parameters.AddWithValue("@inv", newInvoiceNum);
                            checkCmd.Parameters.AddWithValue("@id", saleId);
                            int exists = Convert.ToInt32(checkCmd.ExecuteScalar());
                            if (exists > 0)
                            {
                                MessageBox.Show($"An invoice with number '{newInvoiceNum}' already exists in the system.\nPlease choose a unique invoice number.", "Duplicate Invoice", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                if (txtInvoiceNumber != null) txtInvoiceNumber.Focus();
                                return;
                            }
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE Sales 
                        SET InvoiceNumber = @invNum,
                            SaleDate = @sDate,
                            PaymentMethod = @payMethod,
                            CashAmount = @cashAmt,
                            OnlineAmount = @onlineAmt
                        WHERE Id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@invNum", newInvoiceNum);
                        cmd.Parameters.AddWithValue("@sDate", dtpSaleDate.Value);
                        cmd.Parameters.AddWithValue("@payMethod", selectedMode);
                        cmd.Parameters.AddWithValue("@cashAmt", finalCash);
                        cmd.Parameters.AddWithValue("@onlineAmt", finalOnline);
                        cmd.Parameters.AddWithValue("@id", saleId);
                        int affected = cmd.ExecuteNonQuery();

                        if (affected > 0)
                        {
                            string summary = (selectedMode == "Split")
                                ? $"Split Payment (Cash: Rs. {finalCash:N2} | Online: Rs. {finalOnline:N2})"
                                : selectedMode;

                            string invChangeMsg = !string.Equals(newInvoiceNum, invoiceNumber, StringComparison.OrdinalIgnoreCase)
                                ? $"• Invoice Number: {invoiceNumber} ➜ {newInvoiceNum}\n"
                                : $"• Invoice Number: {newInvoiceNum}\n";

                            MessageBox.Show($"Invoice '{newInvoiceNum}' has been updated successfully:\n\n" +
                                            invChangeMsg +
                                            $"• Sale Date: {dtpSaleDate.Value:dd-MM-yyyy HH:mm}\n" +
                                            $"• Payment Method: {summary}\n\n" +
                                            $"Daily Sales Register and cash/online settlement have been updated.",
                                "Sale Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);

                            invoiceNumber = newInvoiceNum;
                            this.DialogResult = DialogResult.OK;
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("No database record was updated. Please refresh and try again.", "Update Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Database error while updating sale: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnFullEdit_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show($"Would you like to open invoice '{invoiceNumber}' in the Sale / Billing Terminal to adjust line items, products, services, stylist assignment, or discounts?", 
                "Open Billing Terminal", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();

                if (MainForm.Instance != null)
                {
                    MainForm.Instance.OpenInvoiceForAdjustment(saleId);
                }
            }
        }

        private void BtnDeleteBill_Click(object sender, EventArgs e)
        {
            using (DeleteBillDialog dlg = new DeleteBillDialog(invoiceNumber))
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
        }
    }
}
