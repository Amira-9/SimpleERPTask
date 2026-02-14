using SimpleERPTask.Data;
using SimpleERPTask.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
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
using System.Windows.Shapes;

namespace SimpleERPTask.Views
{
    /// <summary>
    /// Interaction logic for ManageInvoicesWindow.xaml
    /// </summary>
    public partial class ManageInvoicesWindow : Window
    {
        public ManageInvoicesWindow()
        {
            InitializeComponent();
            LoadInvoices();
        }


        private void LoadInvoices()
        {
            try
            {
                DbHelper db = new DbHelper();
                using (SqlConnection conn = db.GetConnection())
                {
                    conn.Open();

                    string query = @"SELECT inv.Id, inv.InvoiceNumber, inv.InvoiceDate, inv.TotalAmount, 
                                    c.Name AS CustomerName
                             FROM Invoices inv
                             INNER JOIN Customers c ON inv.CustomerId = c.Id";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    SqlDataReader reader = cmd.ExecuteReader();

                    List<InvoiceDisplay> invoices = new List<InvoiceDisplay>();

                    while (reader.Read())
                    {
                        invoices.Add(new InvoiceDisplay
                        {
                            Id = Convert.ToInt32(reader["Id"]),
                            InvoiceNumber = reader["InvoiceNumber"].ToString(),
                            CustomerName = reader["CustomerName"].ToString(),
                            InvoiceDate = Convert.ToDateTime(reader["InvoiceDate"]),
                            TotalAmount = Convert.ToDecimal(reader["TotalAmount"])
                        });
                    }
                    reader.Close();

                    dgInvoices.ItemsSource = invoices;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            // نجيب الصف اللي تم الضغط عليه
            var invoice = (InvoiceDisplay)((FrameworkElement)sender).DataContext;

            if (invoice != null)
            {
                // فتح MainWindow أو نافذة تعديل الفاتورة وتمرير البيانات
                MainWindow editWindow = new MainWindow(invoice.Id); // نعمل constructor جديد بـ invoiceId
                editWindow.ShowDialog();

                // بعد الإغلاق، نعيد تحميل الفواتير
                LoadInvoices();
            }
        }
        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgInvoices.SelectedItem == null)
                return;

            var invoice = (InvoiceDisplay)dgInvoices.SelectedItem;

            var result = MessageBox.Show(
                $"Are you sure you want to delete invoice {invoice.InvoiceNumber}?",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    DbHelper db = new DbHelper();
                    using (SqlConnection conn = db.GetConnection())
                    {
                        conn.Open();

                        // أولاً نحذف البنود المرتبطة بالفاتورة
                        string deleteItems = "DELETE FROM InvoiceItems WHERE InvoiceId=@InvoiceId";
                        SqlCommand cmdItems = new SqlCommand(deleteItems, conn);
                        cmdItems.Parameters.AddWithValue("@InvoiceId", invoice.Id);
                        cmdItems.ExecuteNonQuery();

                        // ثانياً نحذف الفاتورة نفسها
                        string deleteInvoice = "DELETE FROM Invoices WHERE Id=@InvoiceId";
                        SqlCommand cmdInvoice = new SqlCommand(deleteInvoice, conn);
                        cmdInvoice.Parameters.AddWithValue("@InvoiceId", invoice.Id);
                        cmdInvoice.ExecuteNonQuery();

                        MessageBox.Show("Invoice deleted successfully!");

                        // تحديث الجدول بعد الحذف
                        //LoadInvoices();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

    }
}
