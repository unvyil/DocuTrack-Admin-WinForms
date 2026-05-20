using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using QRCoder; // Ensure QRCoder is installed via NuGet

namespace DocuTrack_Admin
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();

            // 1. Initial Load & Grid Selection
            this.Load += Form1_Load;
            dataGridView1.SelectionChanged += DataGridView1_SelectionChanged;

            // 2. Wire up all Action Buttons
            // (Verify these exact names match your Properties window in the Designer)
            btnAdd.Click += btnAdd_Click;
            btnSaveDocu.Click += btnSaveDocu_Click; // The Save button to POST data
            btnApprove.Click += btnApprove_Click;
            btnReject.Click += btnReject_Click;
            btnReview.Click += btnReview_Click;

            // Assuming your QR Generate button is named btnGenerate or button6
            // Change the name here if it throws a "does not exist" error
            btnGenerate.Click += btnGenerate_Click;
        }

        // ==========================================
        // 1. LOAD MASTERLIST DATA
        // ==========================================
        private async void Form1_Load(object sender, EventArgs e)
        {
            await LoadData();
        }

        private async Task LoadData()
        {
            try
            {
                using (var client = SupabaseService.CreateClient())
                {
                    var response = await client.GetAsync("documents");
                    string json = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        var data = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Document>>(json);
                        dataGridView1.DataSource = data;

                        // Update Dashboard Counters
                        lbl_Pending.Text = data.Count(d => d.status == "Pending").ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading Masterlist: " + ex.Message);
            }
        }

        // ==========================================
        // 2. SELECT ITEM: LOAD HISTORY & POPULATE UI
        // ==========================================
        private async void DataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow != null)
            {
                var selectedDoc = (Document)dataGridView1.CurrentRow.DataBoundItem;
                if (selectedDoc != null)
                {
                    // A. Populate Text Boxes & Combo Boxes
                    txtID.Text = selectedDoc.document_id;
                    txtTitle.Text = selectedDoc.title;
                    txtDesc.Text = selectedDoc.description;
                    txtSubmitted.Text = selectedDoc.submitted_by;
                    txtStatus.Text = selectedDoc.status;

                    if (cbType.Items.Contains(selectedDoc.doc_type))
                        cbType.SelectedItem = selectedDoc.doc_type;

                    // B. Safely Sync the DateTimePicker from Supabase Database
                    if (selectedDoc.date_submitted != null && selectedDoc.date_submitted != DateTime.MinValue)
                    {
                        dateTimePicker1.Value = selectedDoc.date_submitted;
                    }

                    // C. Automatically fetch the routing trail for dataGridView2
                    await LoadRoutingHistory(selectedDoc.document_id);
                }
            }
        }

        private async Task LoadRoutingHistory(string docId)
        {
            try
            {
                using (var client = SupabaseService.CreateClient())
                {
                    var response = await client.GetAsync($"routing_history?document_id=eq.{docId}");
                    string json = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        var history = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Document>>(json);
                        dataGridView2.DataSource = history;
                        dataGridView2.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                    }
                }
            }
            catch { /* Silently ignore history load errors */ }
        }

        // ==========================================
        // 3. CREATE & SAVE NEW DOCUMENT
        // ==========================================
        private void btnAdd_Click(object sender, EventArgs e)
        {
            // A. Clear Fields
            txtTitle.Clear();
            txtDesc.Clear();
            txtSubmitted.Clear();
            txtStatus.Clear();
            cbType.SelectedIndex = -1;
            pictureBox1.Image = null;

            // B. Reset DateTimePicker to right now
            dateTimePicker1.Value = DateTime.Now;

            // C. Generate Auto-Incrementing ID
            var currentData = (List<Document>)dataGridView1.DataSource;
            string newId = "DMT-" + (currentData != null && currentData.Count > 0 ? (currentData.Count + 1).ToString("D3") : "001");

            txtID.Text = newId;
            MessageBox.Show($"Form cleared. New Document ID [{newId}] generated. Please fill in details and click Save.");
        }

        private async void btnSaveDocu_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtID.Text) || string.IsNullOrEmpty(txtTitle.Text))
            {
                MessageBox.Show("Please ensure you have generated an ID and entered a Title.");
                return;
            }

            // Store the ID so we can find it in the grid after saving
            string savedDocId = txtID.Text;

            var newDoc = new
            {
                document_id = savedDocId,
                title = txtTitle.Text,
                description = txtDesc.Text,
                submitted_by = txtSubmitted.Text,
                doc_type = cbType.SelectedItem?.ToString() ?? "Form",
                date_submitted = dateTimePicker1.Value.ToUniversalTime(),
                status = "Pending"
            };

            try
            {
                using (var client = SupabaseService.CreateClient())
                {
                    string json = Newtonsoft.Json.JsonConvert.SerializeObject(newDoc);
                    var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                    var response = await client.PostAsync("documents", content);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("New Document Saved to Database!");

                        // 1. Refresh the Masterlist (dataGridView1)
                        await LoadData();

                        // 2. Find and highlight the new row (This auto-triggers dataGridView2!)
                        SelectRowById(savedDocId);
                    }
                    else
                    {
                        MessageBox.Show("Error saving: " + await response.Content.ReadAsStringAsync());
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Connection Error: " + ex.Message);
            }
        }

        private void SelectRowById(string docId)
        {
            // Loop through the grid to find the newly added document
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.DataBoundItem is Document doc && doc.document_id == docId)
                {
                    // Select the row and set the cursor focus
                    row.Selected = true;
                    dataGridView1.CurrentCell = row.Cells[0];

                    // We break the loop because the SelectionChanged event will now 
                    // automatically fire and load the Routing History for dataGridView2!
                    break;
                }
            }
        }

        // ==========================================
        // 4. UPDATED STATUS LOGIC
        // ==========================================

        private async void btnApprove_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtID.Text)) return;
            await UpdateDocumentStatus(txtID.Text, "Approved");
        }

        private async void btnReject_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtID.Text)) return;
            await UpdateDocumentStatus(txtID.Text, "Rejected");
        }

        private async void btnReview_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtID.Text)) return;
            await UpdateDocumentStatus(txtID.Text, "In Review");
        }

        private async Task UpdateDocumentStatus(string docId, string newStatus)
        {
            try
            {
                // 1. Setup the connection
                using (var client = new HttpClient())
                {
                    // IMPORTANT: Replace these with your actual Supabase details
                    string url = "YOUR_SUPABASE_URL/rest/v1/documents?document_id=eq." + docId;
                    client.DefaultRequestHeaders.Add("apikey", "YOUR_SUPABASE_ANON_KEY");
                    client.DefaultRequestHeaders.Add("Authorization", "Bearer YOUR_SUPABASE_ANON_KEY");

                    // 2. Patch the status
                    var payload = Newtonsoft.Json.JsonConvert.SerializeObject(new { status = newStatus });
                    var content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");

                    var response = await client.PatchAsync(url, content);

                    if (response.IsSuccessStatusCode)
                    {
                        // 3. Fetch the updated list to refresh the dashboard
                        // This replaces the .From() method that was causing your error
                        var getResponse = await client.GetAsync("YOUR_SUPABASE_URL/rest/v1/documents?select=*");
                        string json = await getResponse.Content.ReadAsStringAsync();

                        var allDocs = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Document>>(json);

                        // 4. Update the UI Labels (Ensure using System.Linq; is at the top of your file!)
                        if (allDocs != null)
                        {
                            lbl_Pending.Text = allDocs.Count(d => d.status == "Pending").ToString();
                            lbl_Review.Text = allDocs.Count(d => d.status == "In Review").ToString();
                            lbl_Approved.Text = allDocs.Count(d => d.status == "Approved").ToString();
                        }

                        MessageBox.Show($"Document {docId} status updated to {newStatus}.");
                    }
                    else
                    {
                        MessageBox.Show("Server Error: " + await response.Content.ReadAsStringAsync());
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
        // ==========================================
        // 5. QR CODE GENERATOR
        // ==========================================
        private void btnGenerate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtID.Text))
            {
                MessageBox.Show("Please ensure there is a Document ID before generating a QR Code.");
                return;
            }

            string qrData = $"ID: {txtID.Text} | Title: {txtTitle.Text} | Submitted: {dateTimePicker1.Value.ToShortDateString()}";

            using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
            {
                QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrData, QRCodeGenerator.ECCLevel.Q);
                QRCode qrCode = new QRCode(qrCodeData);
                Bitmap qrCodeImage = qrCode.GetGraphic(20);

                pictureBox1.Image = qrCodeImage;
                pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            }
        }
    }
}