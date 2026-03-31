using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using ExpenseManagementSystem.Models;

namespace ExpenseManagementSystem.Controllers
{
    [Authorize]
    public class ExpenseController : Controller
    {
        DBHelper db = new DBHelper();

        public ActionResult List()
        {
            ViewBag.Title = "Manage Expenses";
            string query = @"
                SELECT e.*, c.CategoryName, u.FullName 
                FROM Expenses e 
                JOIN Categories c ON e.CategoryId = c.CategoryId 
                JOIN Users u ON e.UserId = u.UserId
                ORDER BY e.ExpenseDate DESC";
            
            DataTable dt = db.ExecuteQuery(query);
            return View(dt);
        }

        [HttpGet]
        public ActionResult Add()
        {
            ViewBag.Categories = db.ExecuteQuery("SELECT * FROM Categories");
            return View();
        }

        [HttpPost]
        public ActionResult Add(int categoryId, decimal amount, string description)
        {
            string query = "INSERT INTO Expenses (UserId, CategoryId, Amount, Description, Status) VALUES (@UserId, @CategoryId, @Amount, @Description, 'Pending')";
            SqlParameter[] p = {
                new SqlParameter("@UserId", Session["UserId"]),
                new SqlParameter("@CategoryId", categoryId),
                new SqlParameter("@Amount", amount),
                new SqlParameter("@Description", description)
            };

            db.ExecuteNonQuery(query, p);

            // Add Notification
            string notifyQuery = "INSERT INTO Notifications (UserId, Message) VALUES (@UserId, @Message)";
            SqlParameter[] np = {
                new SqlParameter("@UserId", Session["UserId"]),
                new SqlParameter("@Message", "Your expense of ₹" + amount + " has been submitted for approval.")
            };
            db.ExecuteNonQuery(notifyQuery, np);

            return RedirectToAction("List");
        }

        public ActionResult UpdateStatus(int id, string status, string returnUrl = "List")
        {
            if (Session["Role"]?.ToString() != "Admin") return RedirectToAction("List");

            string query = "UPDATE Expenses SET Status = @Status WHERE ExpenseId = @Id";
            List<SqlParameter> p = new List<SqlParameter> {
                new SqlParameter("@Status", status),
                new SqlParameter("@Id", id)
            };
            db.ExecuteNonQuery(query, p.ToArray());

            if(returnUrl == "Dashboard") return RedirectToAction("Dashboard", "Home");
            return RedirectToAction("List");
        }

        public ActionResult Delete(int id)
        {
            db.ExecuteNonQuery("DELETE FROM Expenses WHERE ExpenseId = " + id);
            return RedirectToAction("List");
        }
    }
}
