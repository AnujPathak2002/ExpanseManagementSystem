using System.Web;
using System.Web.Optimization;

namespace ExpenseManagementSystem
{
    public class BundleConfig
    {
        // For this project, we are using CDNs for Bootstrap and jQuery in _Layout.cshtml
        // to ensure a smooth dry run without needing local JS/CSS files.
        public static void RegisterBundles(BundleCollection bundles)
        {
            // Only including existing custom CSS
            bundles.Add(new StyleBundle("~/Content/css").Include(
                      "~/Content/site.css"));

            // Enabling optimizations can be set to true if needed
            BundleTable.EnableOptimizations = false;
        }
    }
}
