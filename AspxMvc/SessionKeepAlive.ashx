<%@ WebHandler Language="C#" Class="AspxMvc.SessionKeepAlive" %>
using System;
using System.Web;
using System.Web.SessionState;

namespace AspxMvc
{
    public class SessionKeepAlive : IHttpHandler, IRequiresSessionState
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            if (context.Session != null && context.Session["userName"] != null)
            {
                context.Session["keepalive"] = DateTime.UtcNow.Ticks;
                context.Response.StatusCode = 204;
            }
            else
            {
                context.Response.StatusCode = 401;
            }
        }

        public bool IsReusable => true;
    }
}
