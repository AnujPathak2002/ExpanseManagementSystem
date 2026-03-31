using System;
using System.Collections.Generic;
using System.Data;
using System.Web.Mvc;
using ExpenseManagementSystem.Models;
using Newtonsoft.Json;

namespace ExpenseManagementSystem.Controllers
{
    public class HomeController : Controller
    {
        DBHelper db = new DBHelper();

        // Public Landing Page
        public ActionResult Index()
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Dashboard");
            ViewBag.Title = "Welcome to ExpensePro";
            return View();
        }

        // Private Dashboard
        [Authorize]
        public ActionResult Dashboard()
        {
            ViewBag.Title = "Dashboard Overview";
            string role = Session["Role"]?.ToString() ?? "User";
            int userId = Convert.ToInt32(Session["UserId"]);

            // Auto-Migration: Ensure Budget Column Exists (Quick Fix)
            try {
                db.ExecuteNonQuery("IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Categories' AND COLUMN_NAME = 'Budget') BEGIN ALTER TABLE Categories ADD Budget DECIMAL(18,2) DEFAULT 0 END");
            } catch { /* Ignore if already exists or permission issue */ }

            try {
                // Common Metrics
                string totalExpensesQuery = role == "Admin" 
                    ? "SELECT ISNULL(SUM(Amount), 0) FROM Expenses"
                    : $"SELECT ISNULL(SUM(Amount), 0) FROM Expenses WHERE UserId = {userId}";
                
                ViewBag.TotalExpenses = db.ExecuteScalar(totalExpensesQuery);
                ViewBag.Role = role;

                if (role == "Admin")
                {
                    // ADMIN SPECIFIC
                    // 1. Total Profiles
                    ViewBag.TotalUsers = db.ExecuteScalar("SELECT COUNT(*) FROM Users");

                    // 2. Total Budget
                    ViewBag.TotalBudget = db.ExecuteScalar("SELECT ISNULL(SUM(Budget), 0) FROM Categories");

                    // 3. Pending & Approved
                    ViewBag.PendingAmount = db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM Expenses WHERE Status = 'Pending'");
                    ViewBag.ApprovedAmount = db.ExecuteScalar("SELECT ISNULL(SUM(Amount), 0) FROM Expenses WHERE Status = 'Approved'");

                    // 4. Pending Requests Table
                    ViewBag.PendingRequests = db.ExecuteQuery(@"
                        SELECT TOP 5 e.ExpenseId, e.Amount, e.Description, e.ExpenseDate, u.FullName, c.CategoryName 
                        FROM Expenses e
                        JOIN Users u ON e.UserId = u.UserId
                        JOIN Categories c ON e.CategoryId = c.CategoryId
                        WHERE e.Status = 'Pending'
                        ORDER BY e.ExpenseDate DESC");

                     // 5. Timeline Chart Data (Last 7 Days)
                    ViewBag.TimelineData = db.ExecuteQuery(@"
                        SELECT FORMAT(ExpenseDate, 'dd MMM') as Date, SUM(Amount) as Total 
                        FROM Expenses 
                        WHERE ExpenseDate >= DATEADD(day, -7, GETDATE())
                        GROUP BY FORMAT(ExpenseDate, 'dd MMM'), ExpenseDate
                        ORDER BY ExpenseDate");
                }
                else
                {
                    // USER SPECIFIC
                    ViewBag.MyRecentExpenses = db.ExecuteQuery($@"
                        SELECT TOP 5 e.Amount, e.Description, e.Status, c.CategoryName 
                        FROM Expenses e
                        JOIN Categories c ON e.CategoryId = c.CategoryId
                        WHERE e.UserId = {userId}
                        ORDER BY e.ExpenseDate DESC");
                    
                    ViewBag.PendingAmount = db.ExecuteScalar($"SELECT ISNULL(SUM(Amount), 0) FROM Expenses WHERE Status = 'Pending' AND UserId = {userId}");
                    ViewBag.ApprovedAmount = db.ExecuteScalar($"SELECT ISNULL(SUM(Amount), 0) FROM Expenses WHERE Status = 'Approved' AND UserId = {userId}");
                }

                // Category Data (Budget vs Spend for Admin, Just Spend for User)
                // Category Data
                string catQuery = role == "Admin"
                    ? "SELECT c.CategoryName, c.Budget, ISNULL(SUM(e.Amount), 0) as TotalAmount FROM Categories c LEFT JOIN Expenses e ON c.CategoryId = e.CategoryId GROUP BY c.CategoryName, c.Budget"
                    : $"SELECT c.CategoryName, 0 as Budget, ISNULL(SUM(e.Amount), 0) as TotalAmount FROM Categories c LEFT JOIN Expenses e ON c.CategoryId = e.CategoryId AND e.UserId = {userId} GROUP BY c.CategoryName";
                
                var catData = db.ExecuteQuery(catQuery);
                ViewBag.CategoryJson = JsonConvert.SerializeObject(catData);

                // Timeline Data
                if (role == "Admin")
                {
                    var timelineData = db.ExecuteQuery(@"
                        SELECT FORMAT(ExpenseDate, 'dd MMM') as Date, SUM(Amount) as Total 
                        FROM Expenses 
                        WHERE ExpenseDate >= DATEADD(day, -7, GETDATE())
                        GROUP BY FORMAT(ExpenseDate, 'dd MMM'), ExpenseDate
                        ORDER BY ExpenseDate");
                    ViewBag.TimelineJson = JsonConvert.SerializeObject(timelineData);
                }
                else 
                {
                    ViewBag.TimelineJson = "[]"; // Empty for users for now, or implement user specific timeline
                }
            }
            catch(Exception ex) {
                ViewBag.Error = ex.Message;
                ViewBag.TotalExpenses = 0;
                ViewBag.CategoryJson = "[]";
                ViewBag.TimelineJson = "[]";
            }

            return View();
        }
    }
}
