using System;
using System.Collections.Generic;
using System.Data;
using System.Web.Mvc;
using ExpenseManagementSystem.Models;

namespace ExpenseManagementSystem.Controllers
{
    [Authorize]
    public class UserController : Controller
    {
        DBHelper db = new DBHelper();

        public ActionResult Notifications()
        {
            ViewBag.Title = "My Notifications";
            string query = "SELECT * FROM Notifications WHERE UserId = " + Session["UserId"] + " ORDER BY CreatedAt DESC";
            DataTable dt = db.ExecuteQuery(query);
            return View(dt);
        }
    }
}
