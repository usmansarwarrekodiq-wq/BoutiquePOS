using System;

namespace BoutiquePOS
{
    public partial class SiteMaster : System.Web.UI.MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                SetTopInfo();
            }
        }

        private void SetTopInfo()
        {
            // Set these somewhere after your login:
            // Session["UserName"] = "Alice";
            // Session["ShopName"] = "Downtown";

            var user = Convert.ToString(Session["UserName"]);
            var shop = Convert.ToString(Session["ShopName"]);

            LblUser.Text = string.IsNullOrWhiteSpace(user) ? "-" : user;
            LblShop.Text = string.IsNullOrWhiteSpace(shop) ? "-" : shop;
        }
    }
}
