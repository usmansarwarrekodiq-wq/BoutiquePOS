<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Receipt.aspx.cs" Inherits="BoutiquePOS.Web.Receipt" %>
<!DOCTYPE html>
<html>
<head runat="server">
  <meta charset="utf-8" />
  <title>Receipt</title>
  <asp:Literal ID="LitCss" runat="server" />
</head>
<body>
  <form id="form1" runat="server"></form>
  <asp:Literal ID="LitHtml" runat="server" />
  <script>

      (function () {
          function qs(name) { return new URLSearchParams(location.search).get(name); }
          var shouldPrint = qs('print') === '1';
          var ret = qs('return'); // e.g., PosRegister.aspx

          window.addEventListener('load', function () {
              if (shouldPrint) {
                  try { window.print(); } catch (e) { }
                  // After a short delay:
                  setTimeout(function () {
                      if (window.opener && !window.opener.closed) {
                          // We were a popup: just close
                          try { window.close(); } catch (e) { }
                      } else if (ret) {
                          // Same-tab fallback: navigate back to register
                          location.href = ret;
                      }
                  }, 500);
              }
          });
      })();
  </script>
</body>
</html>
