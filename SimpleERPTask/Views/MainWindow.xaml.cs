using SimpleERPTask.Data;
using SimpleERPTask.Models;
using SimpleERPTask.Views;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SimpleERPTask
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        
        public MainWindow()
        {
            InitializeComponent();
            LoadCustomers();
            LoadItems();
            GenerateInvoiceNumber();
            
            //TestConnection();
        }
        public MainWindow(int invoiceId) : this() // calling default constructor
        {
            if (invoiceId > 0)
            {
                editingInvoiceId = invoiceId;
                LoadInvoiceForEdit(invoiceId);
            }
        }
        //private void TestConnection()
        //{
        //    try
        //    {
        //        DbHelper db = new DbHelper();

        //        using (SqlConnection conn = db.GetConnection())
        //        {
        //            conn.Open();

        //            string query = "SELECT Name FROM Customers";

        //            SqlCommand cmd = new SqlCommand(query, conn);
        //            SqlDataReader reader = cmd.ExecuteReader();

        //            StringBuilder names = new StringBuilder();

        //            while (reader.Read())
        //            {
        //                names.AppendLine(reader["Name"].ToString());
        //            }

        //            MessageBox.Show(names.ToString(), "Customers");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show(ex.Message);
        //    }
        //}
        private void LoadCustomers()
        {
            try
            {
                DbHelper db = new DbHelper();

                using (SqlConnection conn = db.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT Id, Name FROM Customers";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        cbCustomers.Items.Add(new Customer
                        {
                            Id = (int)reader["Id"],
                            Name = reader["Name"].ToString()
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void LoadItems()
        {
            try
            {
                DbHelper db = new DbHelper();

                using (SqlConnection conn = db.GetConnection())
                {
                    conn.Open();
                    string query = "SELECT Id, Name, Price FROM Items";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        cbItems.Items.Add(new Item
                        {
                            Id = (int)reader["Id"],
                            Name = reader["Name"].ToString(),
                            Price = (decimal)reader["Price"]
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        private void GenerateInvoiceNumber()
        {
            try
            {
                DbHelper db = new DbHelper();

                using (SqlConnection conn = db.GetConnection())
                {
                    conn.Open();

                    // نجيب أكبر رقم موجود في جدول الفواتير
                    string query = "SELECT ISNULL(MAX(Id),0)+1 FROM Invoices";
                    SqlCommand cmd = new SqlCommand(query, conn);

                    int nextNumber = Convert.ToInt32(cmd.ExecuteScalar());

                    // شكل الرقم: INV-0001
                    txtInvoiceNumber.Text = $"INV-{nextNumber:0000}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void BtnAddItem_Click(object sender, RoutedEventArgs e)
        {
            if (cbItems.SelectedItem == null || string.IsNullOrWhiteSpace(txtQuantity.Text))
            {
                MessageBox.Show("Please select an item and enter quantity.");
                return;
            }

            var selectedItem = (Item)cbItems.SelectedItem;

            if (!int.TryParse(txtQuantity.Text, out int qty))
            {
                MessageBox.Show("Quantity must be a number.");
                return;
            }

            // إنشاء عنصر الفاتورة مؤقت للعرض في DataGrid
            var invoiceItem = new InvoiceItem
            {
                ItemId = selectedItem.Id,
                ItemName = selectedItem.Name, // لو ضفتنا property مؤقتة للعرض
                Quantity = qty,
                UnitPrice = selectedItem.Price
            };

            dgInvoiceItems.Items.Add(invoiceItem);

            // تحديث الإجمالي
            decimal total = 0;
            foreach (InvoiceItem item in dgInvoiceItems.Items)
                total += item.Total;

            txtTotalAmount.Text = total.ToString("F2");
        }

        private int editingInvoiceId = 0; // 0 يعني فاتورة جديدة، >0 يعني تعديل فاتورة موجودة

        private void BtnSaveInvoice_Click(object sender, RoutedEventArgs e)
        {
            // 1️⃣ التأكد من اختيار عميل
            if (cbCustomers.SelectedItem == null)
            {
                MessageBox.Show("Please select a customer.");
                return;
            }

            // 2️⃣ التأكد من وجود عنصر واحد على الأقل
            if (dgInvoiceItems.Items.Count == 0)
            {
                MessageBox.Show("Please add at least one item.");
                return;
            }

            try
            {
                DbHelper db = new DbHelper();

                using (SqlConnection conn = db.GetConnection())
                {
                    conn.Open();

                    if (editingInvoiceId > 0)
                    {
                        // 3️⃣ تعديل فاتورة موجودة
                        string updateInvoice = @"UPDATE Invoices 
                                         SET InvoiceDate=@InvoiceDate, CustomerId=@CustomerId, TotalAmount=@TotalAmount 
                                         WHERE Id=@InvoiceId";

                        SqlCommand cmdUpdate = new SqlCommand(updateInvoice, conn);
                        cmdUpdate.Parameters.AddWithValue("@InvoiceDate", dpInvoiceDate.SelectedDate ?? DateTime.Now);
                        cmdUpdate.Parameters.AddWithValue("@CustomerId", cbCustomers.SelectedValue);
                        cmdUpdate.Parameters.AddWithValue("@TotalAmount", decimal.Parse(txtTotalAmount.Text));
                        cmdUpdate.Parameters.AddWithValue("@InvoiceId", editingInvoiceId);
                        cmdUpdate.ExecuteNonQuery();

                        // حذف البنود القديمة
                        string deleteItems = "DELETE FROM InvoiceItems WHERE InvoiceId=@InvoiceId";
                        SqlCommand cmdDelete = new SqlCommand(deleteItems, conn);
                        cmdDelete.Parameters.AddWithValue("@InvoiceId", editingInvoiceId);
                        cmdDelete.ExecuteNonQuery();

                        // حفظ البنود الجديدة
                        foreach (InvoiceItem item in dgInvoiceItems.Items)
                        {
                            string insertItem = @"INSERT INTO InvoiceItems (InvoiceId, ItemId, Quantity, UnitPrice, Total)
                                          VALUES (@InvoiceId, @ItemId, @Quantity, @UnitPrice, @Total)";
                            SqlCommand cmdItem = new SqlCommand(insertItem, conn);
                            cmdItem.Parameters.AddWithValue("@InvoiceId", editingInvoiceId);
                            cmdItem.Parameters.AddWithValue("@ItemId", item.ItemId);
                            cmdItem.Parameters.AddWithValue("@Quantity", item.Quantity);
                            cmdItem.Parameters.AddWithValue("@UnitPrice", item.UnitPrice);
                            cmdItem.Parameters.AddWithValue("@Total", item.Total);
                            cmdItem.ExecuteNonQuery();
                        }

                        MessageBox.Show("Invoice updated successfully!");
                    }
                    else
                    {
                        // 4️⃣ حفظ فاتورة جديدة
                        string insertInvoice = @"INSERT INTO Invoices (InvoiceNumber, InvoiceDate, CustomerId, TotalAmount)
                                         VALUES (@InvoiceNumber, @InvoiceDate, @CustomerId, @TotalAmount);
                                         SELECT SCOPE_IDENTITY();";

                        SqlCommand cmdInvoice = new SqlCommand(insertInvoice, conn);
                        cmdInvoice.Parameters.AddWithValue("@InvoiceNumber", txtInvoiceNumber.Text);
                        cmdInvoice.Parameters.AddWithValue("@InvoiceDate", dpInvoiceDate.SelectedDate ?? DateTime.Now);
                        cmdInvoice.Parameters.AddWithValue("@CustomerId", cbCustomers.SelectedValue);
                        cmdInvoice.Parameters.AddWithValue("@TotalAmount", decimal.Parse(txtTotalAmount.Text));

                        int invoiceId = Convert.ToInt32(cmdInvoice.ExecuteScalar());

                        // حفظ البنود
                        foreach (InvoiceItem item in dgInvoiceItems.Items)
                        {
                            string insertItem = @"INSERT INTO InvoiceItems (InvoiceId, ItemId, Quantity, UnitPrice, Total)
                                          VALUES (@InvoiceId, @ItemId, @Quantity, @UnitPrice, @Total)";
                            SqlCommand cmdItem = new SqlCommand(insertItem, conn);
                            cmdItem.Parameters.AddWithValue("@InvoiceId", invoiceId);
                            cmdItem.Parameters.AddWithValue("@ItemId", item.ItemId);
                            cmdItem.Parameters.AddWithValue("@Quantity", item.Quantity);
                            cmdItem.Parameters.AddWithValue("@UnitPrice", item.UnitPrice);
                            cmdItem.Parameters.AddWithValue("@Total", item.Total);
                            cmdItem.ExecuteNonQuery();
                        }

                        MessageBox.Show("Invoice saved successfully!");
                    }

                    // 5️⃣ بعد الحفظ: إعادة تعيين النافذة للفاتورة التالية
                    GenerateInvoiceNumber();
                    dgInvoiceItems.Items.Clear();
                    txtTotalAmount.Text = "0.00";
                    editingInvoiceId = 0; // نرجعها ل 0
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }


        private void LoadInvoiceForEdit(int invoiceId)
        {
            try
            {
                DbHelper db = new DbHelper();
                using (SqlConnection conn = db.GetConnection())
                {
                    conn.Open();

                    // تحميل بيانات الفاتورة
                    string query = "SELECT InvoiceNumber, CustomerId, InvoiceDate, TotalAmount FROM Invoices WHERE Id=@Id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Id", invoiceId);

                    SqlDataReader reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        txtInvoiceNumber.Text = reader["InvoiceNumber"].ToString();
                        cbCustomers.SelectedValue = reader["CustomerId"];
                        dpInvoiceDate.SelectedDate = Convert.ToDateTime(reader["InvoiceDate"]);
                    }
                    reader.Close();

                    // تحميل البنود
                    string queryItems = "SELECT ii.ItemId, i.Name, ii.Quantity, ii.UnitPrice " +
                                        "FROM InvoiceItems ii " +
                                        "INNER JOIN Items i ON ii.ItemId=i.Id " +
                                        "WHERE ii.InvoiceId=@InvoiceId";

                    SqlCommand cmdItems = new SqlCommand(queryItems, conn);
                    cmdItems.Parameters.AddWithValue("@InvoiceId", invoiceId);
                    SqlDataReader itemsReader = cmdItems.ExecuteReader();

                    dgInvoiceItems.Items.Clear();

                    while (itemsReader.Read())
                    {
                        dgInvoiceItems.Items.Add(new InvoiceItem
                        {
                            ItemId = Convert.ToInt32(itemsReader["ItemId"]),
                            ItemName = itemsReader["Name"].ToString(),
                            Quantity = Convert.ToInt32(itemsReader["Quantity"]),
                            UnitPrice = Convert.ToDecimal(itemsReader["UnitPrice"])
                        });
                    }
                    itemsReader.Close();

                    // تحديث الإجمالي هنا داخل الميثود
                    UpdateTotal();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        private void UpdateTotal()
        {
            decimal total = 0;
            foreach (InvoiceItem item in dgInvoiceItems.Items)
                total += item.Total;

            txtTotalAmount.Text = total.ToString("F2");
        }

        private void BtnManageInvoices_Click(object sender, RoutedEventArgs e)
        {
            ManageInvoicesWindow manageWindow = new ManageInvoicesWindow();
            manageWindow.Show(); // يفتح الشاشة الجديدة
        }
        private void BtnDeleteItem_Click(object sender, RoutedEventArgs e)
        {
            // نجيب الـ InvoiceItem المرتبط بالزرار
            var button = sender as Button;
            if (button != null)
            {
                var item = button.DataContext as InvoiceItem;
                if (item != null)
                {
                    // إزالة العنصر من الـ DataGrid
                    dgInvoiceItems.Items.Remove(item);

                    // تحديث الإجمالي بعد الحذف
                    UpdateTotal();
                }
            }
        }



    }
}

