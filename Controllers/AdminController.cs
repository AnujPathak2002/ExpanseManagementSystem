using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using ExpenseManagementSystem.Models;

namespace ExpenseManagementSystem.Controllers
{
    [Authorize]
    public class AdminController : Controller
    {
        DBHelper db = new DBHelper();

        // Category Management
        public ActionResult Categories()
        {
            ViewBag.Title = "Category Master";
            // Ensure Budget column exists here too if not hit by Dashboard
            try { db.ExecuteNonQuery("IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Categories' AND COLUMN_NAME = 'Budget') BEGIN ALTER TABLE Categories ADD Budget DECIMAL(18,2) DEFAULT 0 END"); } catch {}

            DataTable dt = db.ExecuteQuery("SELECT * FROM Categories");
            return View(dt);
        }

        [HttpPost]
        public ActionResult AddCategory(string categoryName, string description, decimal budget = 0)
        {
            string query = "INSERT INTO Categories (CategoryName, Description, Budget) VALUES (@Name, @Desc, @Budget)";
            SqlParameter[] p = {
                new SqlParameter("@Name", categoryName),
                new SqlParameter("@Desc", description),
                new SqlParameter("@Budget", budget)
            };
            db.ExecuteNonQuery(query, p);
            return RedirectToAction("Categories");
        }

        // Policy Management
        public ActionResult Policies()
        {
            ViewBag.Title = "Company Policies";
            DataTable dt = db.ExecuteQuery("SELECT * FROM Policies ORDER BY LastUpdated DESC");
            return View(dt);
        }

        [HttpPost]
        public ActionResult AddPolicy(string name, string content)
        {
            string query = "INSERT INTO Policies (PolicyName, PolicyContent) VALUES (@Name, @Content)";
            SqlParameter[] p = {
                new SqlParameter("@Name", name),
                new SqlParameter("@Content", content)
            };
            db.ExecuteNonQuery(query, p);
            return RedirectToAction("Policies");
        }

        // Reports
        public ActionResult Reports(string startDate, string endDate, string status, string category)
        {
            ViewBag.Title = "Expense Reports";
            
            string query = @"
                SELECT e.ExpenseId, e.ExpenseDate, e.Amount, e.Description, e.Status, 
                       u.FullName, c.CategoryName 
                FROM Expenses e
                JOIN Users u ON e.UserId = u.UserId
                JOIN Categories c ON e.CategoryId = c.CategoryId
                WHERE 1=1";
            
            List<SqlParameter> p = new List<SqlParameter>();

            if (!string.IsNullOrEmpty(startDate))
            {
                query += " AND e.ExpenseDate >= @Start";
                p.Add(new SqlParameter("@Start", DateTime.Parse(startDate)));
            }
            if (!string.IsNullOrEmpty(endDate))
            {
                query += " AND e.ExpenseDate <= @End";
                p.Add(new SqlParameter("@End", DateTime.Parse(endDate).AddDays(1).AddSeconds(-1)));
            }
            if (!string.IsNullOrEmpty(status) && status != "All")
            {
                query += " AND e.Status = @Status";
                p.Add(new SqlParameter("@Status", status));
            }
            if (!string.IsNullOrEmpty(category))
            {
                query += " AND c.CategoryName = @Category";
                p.Add(new SqlParameter("@Category", category));
            }

            query += " ORDER BY e.ExpenseDate DESC";

            ViewBag.ReportData = db.ExecuteQuery(query, p.ToArray());
            return View();
        }
    }
}
