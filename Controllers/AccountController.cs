using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.Mvc;
using System.Web.Security;
using ExpenseManagementSystem.Models;

namespace ExpenseManagementSystem.Controllers
{
    public class AccountController : Controller
    {
        DBHelper db = new DBHelper();

        [HttpGet]
        public ActionResult Login()
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Index", "Home");
            return View();
        }

        [HttpPost]
        public ActionResult Login(string username, string password)
        {
            try 
            {
                string query = "SELECT UserId, FullName, Role FROM Users WHERE Username = @Username AND Password = @Password";
                SqlParameter[] p = {
                    new SqlParameter("@Username", username),
                    new SqlParameter("@Password", password)
                };

                DataTable dt = db.ExecuteQuery(query, p);
                if (dt.Rows.Count > 0)
                {
                    string role = dt.Rows[0]["Role"].ToString();
                    FormsAuthentication.SetAuthCookie(username, false);
                    Session["UserId"] = dt.Rows[0]["UserId"];
                    Session["Role"] = role;
                    Session["FullName"] = dt.Rows[0]["FullName"];

                    return RedirectToAction("Dashboard", "Home");
                }

                ViewBag.Error = "Invalid Username or Password";
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.Error = "System Error: " + ex.Message;
                return View();
            }
        }

        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
