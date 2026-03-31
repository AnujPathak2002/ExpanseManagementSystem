using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using ExpenseManagementSystem.Models;

namespace ExpenseManagementSystem.Controllers
{
    public class FinanceController : Controller
    {
        private DBHelper db = new DBHelper();

        public FinanceController()
        {
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            try
            {
                // Create F_Users
                db.ExecuteNonQuery(@"
                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='F_Users' and xtype='U')
                    CREATE TABLE F_Users (
                        UserId INT PRIMARY KEY IDENTITY(1,1),
                        Username NVARCHAR(50) UNIQUE NOT NULL,
                        Password NVARCHAR(100) NOT NULL,
                        FullName NVARCHAR(100) NOT NULL,
                        Role NVARCHAR(50) NOT NULL
                    )");

                // Create F_Income
                db.ExecuteNonQuery(@"
                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='F_Income' and xtype='U')
                    CREATE TABLE F_Income (
                        IncomeId INT PRIMARY KEY IDENTITY(1,1),
                        CompanyName NVARCHAR(150),
                        Amount DECIMAL(18,2) NOT NULL,
                        PaymentMode NVARCHAR(50),
                        IncomeDate DATETIME NOT NULL,
                        Description NVARCHAR(MAX),
                        ChequeNum NVARCHAR(100),
                        UpiTransNum NVARCHAR(100),
                        CardOwner NVARCHAR(150),
                        CardNumber NVARCHAR(100),
                        ScreenshotPath NVARCHAR(MAX),
                        ReceivedBy NVARCHAR(150)
                    )
                    ELSE BEGIN
                        IF COL_LENGTH('F_Income','ChequeNum') IS NULL BEGIN
                            ALTER TABLE F_Income ADD ChequeNum NVARCHAR(100), UpiTransNum NVARCHAR(100), CardOwner NVARCHAR(150), CardNumber NVARCHAR(100), ScreenshotPath NVARCHAR(MAX), ReceivedBy NVARCHAR(150)
                        END
                    END");

                // Create F_AssignedFunds
                db.ExecuteNonQuery(@"
                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='F_AssignedFunds' and xtype='U')
                    CREATE TABLE F_AssignedFunds (
                        FundId INT PRIMARY KEY IDENTITY(1,1),
                        AssignedToUserId INT,
                        Amount DECIMAL(18,2) NOT NULL,
                        Purpose NVARCHAR(MAX),
                        AssignDate DATETIME NOT NULL,
                        IncomeId INT,
                        FOREIGN KEY (AssignedToUserId) REFERENCES F_Users(UserId)
                    )
                    ELSE BEGIN
                        IF COL_LENGTH('F_AssignedFunds','IncomeId') IS NULL BEGIN
                            ALTER TABLE F_AssignedFunds ADD IncomeId INT
                        END
                    END");

                // Create F_FundDetails
                db.ExecuteNonQuery(@"
                    IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='F_FundDetails' and xtype='U')
                    CREATE TABLE F_FundDetails (
                        DetailId INT PRIMARY KEY IDENTITY(1,1),
                        FundId INT,
                        ItemName NVARCHAR(150),
                        Amount DECIMAL(18,2) NOT NULL,
                        Purpose NVARCHAR(MAX),
                        DetailDate DATETIME NOT NULL,
                        FOREIGN KEY (FundId) REFERENCES F_AssignedFunds(FundId)
                    )");

                // Seed Data
                var count = db.ExecuteScalar("SELECT COUNT(*) FROM F_Users");
                if (Convert.ToInt32(count) == 0)
                {
                    db.ExecuteNonQuery("INSERT INTO F_Users (Username, Password, FullName, Role) VALUES ('rohit', '1234', 'Rohit Sir', 'SuperAdmin')");
                    db.ExecuteNonQuery("INSERT INTO F_Users (Username, Password, FullName, Role) VALUES ('ashu', '1234', 'Ashutosh HR', 'Admin')");
                    db.ExecuteNonQuery("INSERT INTO F_Users (Username, Password, FullName, Role) VALUES ('abhishek', '1234', 'Abhishek', 'Accountant')");
                    db.ExecuteNonQuery("INSERT INTO F_Users (Username, Password, FullName, Role) VALUES ('gaurav', '1234', 'Gaurav', 'Accountant')");
                }
            }
            catch { /* Ignore migration errors in constructor */ }
        }

        // ---------- Authentication ----------
        [HttpGet]
        public ActionResult Login()
        {
            if (Session["FRole"] != null) return RedirectToRoleDashboard(Session["FRole"].ToString());
            ViewBag.Title = "Finance Login";
            return View();
        }

        [HttpPost]
        public ActionResult Login(string username, string password)
        {
            try
            {
                SqlParameter[] p = {
                    new SqlParameter("@U", username),
                    new SqlParameter("@P", password)
                };
                DataTable dt = db.ExecuteQuery("SELECT UserId, FullName, Role FROM F_Users WHERE Username=@U AND Password=@P", p);
                
                if (dt.Rows.Count > 0)
                {
                    Session["FUserId"] = dt.Rows[0]["UserId"];
                    Session["FRole"] = dt.Rows[0]["Role"];
                    Session["FFullName"] = dt.Rows[0]["FullName"];
                    return RedirectToRoleDashboard(Session["FRole"].ToString());
                }
                ViewBag.Error = "Invalid finance credentials.";
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View();
            }
        }

        public ActionResult Logout()
        {
            Session.Remove("FUserId");
            Session.Remove("FRole");
            Session.Remove("FFullName");
            return RedirectToAction("Login");
        }

        private ActionResult RedirectToRoleDashboard(string role)
        {
            if (role == "SuperAdmin") return RedirectToAction("SuperAdminDashboard");
            if (role == "Admin") return RedirectToAction("AdminDashboard");
            if (role == "Accountant") return RedirectToAction("AccountantDashboard");
            return RedirectToAction("Login");
        }

        // ---------- Super Admin (Rohit Sir) ----------
        public ActionResult SuperAdminDashboard()
        {
            if (Session["FRole"]?.ToString() != "SuperAdmin") return RedirectToAction("Login");
            ViewBag.Title = "Global Dashboard";
            
            // Stats
            ViewBag.TotalIncome = Convert.ToDecimal(db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM F_Income"));
            ViewBag.TotalAssigned = Convert.ToDecimal(db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM F_AssignedFunds"));
            ViewBag.TotalSpentActual = Convert.ToDecimal(db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM F_FundDetails"));
            
            ViewBag.RecentIncome = db.ExecuteQuery("SELECT TOP 10 * FROM F_Income ORDER BY IncomeDate DESC");
            ViewBag.FundDistributions = db.ExecuteQuery(@"
                SELECT u.FullName, sum(f.Amount) as Assigned, ISNULL((SELECT SUM(Amount) FROM F_FundDetails d WHERE d.FundId = f.FundId), 0) as Spent
                FROM F_AssignedFunds f
                JOIN F_Users u ON f.AssignedToUserId = u.UserId
                GROUP BY u.FullName, f.FundId");

            return View();
        }

        // ---------- Admin (Ashutosh HR) ----------
        public ActionResult AdminDashboard()
        {
            if (Session["FRole"]?.ToString() != "Admin") return RedirectToAction("Login");
            ViewBag.Title = "Admin Dashboard";

            decimal inc = Convert.ToDecimal(db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM F_Income"));
            decimal asg = Convert.ToDecimal(db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM F_AssignedFunds"));
            
            ViewBag.TotalIncome = inc;
            ViewBag.TotalAssigned = asg;
            ViewBag.AvailableBalance = inc - asg;

            // Updated Income Query (Calculate exact mathematical RowAvailableBalance for Assigning via modal)
            ViewBag.Incomes = db.ExecuteQuery(@"
                SELECT i.*, 
                       (i.Amount - ISNULL((SELECT SUM(Amount) FROM F_AssignedFunds a WHERE a.IncomeId = i.IncomeId), 0)) as RowAvailableBalance
                FROM F_Income i 
                ORDER BY i.IncomeDate DESC");
            
            ViewBag.Accountants = db.ExecuteQuery("SELECT UserId, FullName FROM F_Users WHERE Role='Accountant'");
            
            // Updated AssignedFunds query (pull actual Income source name if available)
            ViewBag.AssignedFunds = db.ExecuteQuery(@"
                SELECT f.FundId, u.FullName, f.Amount, f.Purpose, f.AssignDate, i.CompanyName as SourceName,
                       ISNULL((SELECT SUM(Amount) FROM F_FundDetails d WHERE d.FundId=f.FundId), 0) as Spent
                FROM F_AssignedFunds f
                JOIN F_Users u ON f.AssignedToUserId = u.UserId
                LEFT JOIN F_Income i ON f.IncomeId = i.IncomeId
                ORDER BY f.AssignDate DESC");

            return View();
        }

        [HttpPost]
        public ActionResult AddIncome(string CompanyName, decimal Amount, string PaymentMode, string Description, 
                                      string ChequeNum, string UpiTransNum, string CardOwner, string CardNumber, 
                                      System.Web.HttpPostedFileBase PaymentScreenshot)
        {
            if (Session["FRole"]?.ToString() != "Admin") return RedirectToAction("Login");
            
            string screenPath = null;
            if (PaymentScreenshot != null && PaymentScreenshot.ContentLength > 0)
            {
                string fileName = Guid.NewGuid().ToString() + System.IO.Path.GetExtension(PaymentScreenshot.FileName);
                string virtualPath = "~/Content/Uploads/" + fileName;
                string physicalPath = Server.MapPath(virtualPath);
                
                System.IO.Directory.CreateDirectory(Server.MapPath("~/Content/Uploads/"));
                PaymentScreenshot.SaveAs(physicalPath);
                screenPath = virtualPath;
            }

            string recBy = Session["FFullName"]?.ToString();

            SqlParameter[] p = {
                new SqlParameter("@C", CompanyName ?? (object)DBNull.Value),
                new SqlParameter("@A", Amount),
                new SqlParameter("@P", PaymentMode ?? (object)DBNull.Value),
                new SqlParameter("@D", Description ?? (object)DBNull.Value),
                new SqlParameter("@CN", ChequeNum ?? (object)DBNull.Value),
                new SqlParameter("@UTN", UpiTransNum ?? (object)DBNull.Value),
                new SqlParameter("@CO", CardOwner ?? (object)DBNull.Value),
                new SqlParameter("@CDN", CardNumber ?? (object)DBNull.Value),
                new SqlParameter("@SP", screenPath ?? (object)DBNull.Value),
                new SqlParameter("@RB", recBy ?? (object)DBNull.Value)
            };
            db.ExecuteNonQuery(@"
                INSERT INTO F_Income(CompanyName, Amount, PaymentMode, IncomeDate, Description, ChequeNum, UpiTransNum, CardOwner, CardNumber, ScreenshotPath, ReceivedBy) 
                VALUES(@C, @A, @P, GETDATE(), @D, @CN, @UTN, @CO, @CDN, @SP, @RB)", p);
            
            return RedirectToAction("AdminDashboard");
        }

        [HttpPost]
        public ActionResult AssignFund(int IncomeId, int AssignedToUserId, decimal Amount, string Purpose)
        {
            if (Session["FRole"]?.ToString() != "Admin") return RedirectToAction("Login");
            SqlParameter[] p = {
                new SqlParameter("@I", IncomeId),
                new SqlParameter("@U", AssignedToUserId),
                new SqlParameter("@A", Amount),
                new SqlParameter("@P", Purpose)
            };
            db.ExecuteNonQuery("INSERT INTO F_AssignedFunds(IncomeId, AssignedToUserId, Amount, Purpose, AssignDate) VALUES(@I, @U, @A, @P, GETDATE())", p);
            return RedirectToAction("AdminDashboard");
        }

        public JsonResult GetFundDetails(int id)
        {
            DataTable dt = db.ExecuteQuery($"SELECT ItemName, Amount, Purpose, FORMAT(DetailDate, 'yyyy-MM-dd') as Date FROM F_FundDetails WHERE FundId = {id}");
            List<Dictionary<string, object>> rows = new List<Dictionary<string, object>>();
            foreach (DataRow dr in dt.Rows)
            {
                var row = new Dictionary<string, object>();
                foreach (DataColumn col in dt.Columns) row.Add(col.ColumnName, dr[col]);
                rows.Add(row);
            }
            return Json(rows, JsonRequestBehavior.AllowGet);
        }

        public ActionResult TransactionLog()
        {
            string role = Session["FRole"]?.ToString();
            if (role != "Admin" && role != "SuperAdmin") return RedirectToAction("Login");
            ViewBag.Title = "Transaction Log";

            ViewBag.TotalIncome = Convert.ToDecimal(db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM F_Income"));
            ViewBag.TotalAssigned = Convert.ToDecimal(db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM F_AssignedFunds"));
            ViewBag.TotalSpentActual = Convert.ToDecimal(db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM F_FundDetails"));

            ViewBag.Transactions = db.ExecuteQuery(@"
                SELECT 'INCOME' as TransType, CompanyName as FromName, ReceivedBy as ToName, Amount, IncomeDate as TransDate, Description as Purpose, 'Mode: ' + ISNULL(PaymentMode, '') + CASE WHEN PaymentMode = 'Cheque' THEN ' | Chk: ' + ISNULL(ChequeNum, '') WHEN PaymentMode = 'UPI' THEN ' | ' + ISNULL(UpiTransNum, '') WHEN PaymentMode = 'Card' THEN ' | ' + ISNULL(CardOwner, '') + ' ' + ISNULL(CardNumber, '') ELSE '' END as Details 
                FROM F_Income
                UNION ALL
                SELECT 'HR ASSIGNMENT' as TransType, i.CompanyName as FromName, u.FullName as ToName, f.Amount, f.AssignDate as TransDate, f.Purpose, 'Assigned from Income #' + CAST(f.IncomeId as nvarchar) as Details
                FROM F_AssignedFunds f 
                JOIN F_Users u ON f.AssignedToUserId = u.UserId
                LEFT JOIN F_Income i ON f.IncomeId = i.IncomeId
                UNION ALL
                SELECT 'ACCOUNTANT EXPENSE' as TransType, u.FullName as FromName, d.ItemName as ToName, d.Amount, d.DetailDate as TransDate, d.Purpose, 'Tracked to Fund #' + CAST(d.FundId as nvarchar) as Details
                FROM F_FundDetails d 
                JOIN F_AssignedFunds f ON d.FundId = f.FundId
                JOIN F_Users u ON f.AssignedToUserId = u.UserId
                ORDER BY TransDate ASC
            ");

            return View();
        }

        // ---------- Accountant (Abhishek, Gaurav) ----------
        public ActionResult AccountantDashboard()
        {
            if (Session["FRole"]?.ToString() != "Accountant") return RedirectToAction("Login");
            ViewBag.Title = "Accountant Portal";
            
            int uId = Convert.ToInt32(Session["FUserId"]);
            
            ViewBag.MyFunds = db.ExecuteQuery($@"
                SELECT f.FundId, f.Amount, f.Purpose, f.AssignDate, i.CompanyName as SourceName,
                       ISNULL((SELECT SUM(Amount) FROM F_FundDetails d WHERE d.FundId=f.FundId), 0) as SpentAmount
                FROM F_AssignedFunds f
                LEFT JOIN F_Income i ON f.IncomeId = i.IncomeId
                WHERE f.AssignedToUserId = {uId}
                ORDER BY f.AssignDate DESC");
            
            ViewBag.MyTransactions = db.ExecuteQuery($@"
                SELECT d.ItemName, d.Amount, d.Purpose, d.DetailDate as TransDate, f.Purpose as FundPurpose
                FROM F_FundDetails d
                JOIN F_AssignedFunds f ON d.FundId = f.FundId
                WHERE f.AssignedToUserId = {uId}
                ORDER BY d.DetailDate DESC");
            
            return View();
        }

        [HttpPost]
        public ActionResult AddFundDetail(int FundId, string ItemName, decimal Amount, string Purpose)
        {
            if (Session["FRole"]?.ToString() != "Accountant") return RedirectToAction("Login");
            SqlParameter[] p = {
                new SqlParameter("@F", FundId),
                new SqlParameter("@I", ItemName),
                new SqlParameter("@A", Amount),
                new SqlParameter("@P", Purpose)
            };
            db.ExecuteNonQuery("INSERT INTO F_FundDetails(FundId, ItemName, Amount, Purpose, DetailDate) VALUES(@F, @I, @A, @P, GETDATE())", p);
            return RedirectToAction("AccountantDashboard");
        }
    }
}
