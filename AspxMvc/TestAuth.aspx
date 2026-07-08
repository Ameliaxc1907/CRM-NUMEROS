<%@ Page Language="C#" ValidateRequest="false" %>
<%@ Assembly Name="System.Net.Http, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" %>
<!DOCTYPE html>
<html>
<body>
    <h2>Test SRI Auth via Code Flow (Diagnostic 3)</h2>
    <form method="post">
        RUC: <input type="text" name="ruc" value="<%= Request.Form["ruc"] %>" /><br/><br/>
        Clave: <input type="password" name="clave" value="<%= Request.Form["clave"] %>" /><br/><br/>
        <input type="submit" value="Consultar" />
    </form>
    <hr/>
<%
    if (Request.HttpMethod == "POST") {
        try {
            string ruc = Request.Form["ruc"];
            string clave = Request.Form["clave"];

            System.Net.ServicePointManager.SecurityProtocol = System.Net.SecurityProtocolType.Tls12;
            using (var handler = new System.Net.Http.HttpClientHandler { AllowAutoRedirect = false, UseCookies = true })
            using (var client = new System.Net.Http.HttpClient(handler)) {
                client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/125.0.0.0 Safari/537.36");
                client.DefaultRequestHeaders.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,image/apng,*/*;q=0.8");
                client.DefaultRequestHeaders.Add("Accept-Language", "es-ES,es;q=0.9,en;q=0.8");
                
                string loginUrl = "https://srienlinea.sri.gob.ec/auth/realms/Internet/protocol/openid-connect/auth?client_id=app-sri-claves-angular&redirect_uri=https%3A%2F%2Fsrienlinea.sri.gob.ec%2Fsri-en-linea%2F%2Fcontribuyente%2Fperfil&state=bd5dbd4a-61ee-4862-a82b-f91db4215367&nonce=d2753c1b-39b5-49e1-b0b5-e55bafb6128a&response_mode=fragment&response_type=code&scope=openid";
                var res1 = client.GetAsync(loginUrl).Result;
                string body1 = res1.Content.ReadAsStringAsync().Result;
                
                var match = System.Text.RegularExpressions.Regex.Match(body1, "action=\"(.*?)\"");
                if (match.Success) {
                    string actionUrl = System.Net.WebUtility.HtmlDecode(match.Groups[1].Value);
                    
                    var content = new System.Collections.Generic.Dictionary<string, string> {
                        { "username", ruc },
                        { "usuario", ruc },
                        { "ciAdicional", "" },
                        { "password", clave } // ENVIAR LA CLAVE PLANA AQUI!
                    };
                    
                    var res2 = client.PostAsync(actionUrl, new System.Net.Http.FormUrlEncodedContent(content)).Result;
                    
                    if (res2.StatusCode == System.Net.HttpStatusCode.Found || res2.StatusCode == System.Net.HttpStatusCode.Redirect || res2.StatusCode == System.Net.HttpStatusCode.RedirectMethod) {
                        string redirectUrl = res2.Headers.Location.ToString();
                        Response.Write("<strong>Login Success! Redirected to:</strong> " + redirectUrl + "<br/>");
                        
                        var codeMatch = System.Text.RegularExpressions.Regex.Match(redirectUrl, "code=([^&]+)");
                        if (codeMatch.Success) {
                            string code = codeMatch.Groups[1].Value;
                            
                            var tokenContent = new System.Collections.Generic.Dictionary<string, string> {
                                { "client_id", "app-sri-claves-angular" },
                                { "grant_type", "authorization_code" },
                                { "code", code },
                                { "redirect_uri", "https://srienlinea.sri.gob.ec/sri-en-linea//contribuyente/perfil" }
                            };
                            
                            var reqToken = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, "https://srienlinea.sri.gob.ec/auth/realms/Internet/protocol/openid-connect/token");
                            reqToken.Content = new System.Net.Http.FormUrlEncodedContent(tokenContent);
                            var resToken = client.SendAsync(reqToken).Result;
                            string resTokenBody = resToken.Content.ReadAsStringAsync().Result;
                            
                            var tokenRegex = System.Text.RegularExpressions.Regex.Match(resTokenBody, "\"access_token\":\"(.*?)\"");
                            if (tokenRegex.Success) {
                                string token = tokenRegex.Groups[1].Value;
                                
                                var req3 = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Get, "https://srienlinea.sri.gob.ec/sri-en-linea/sri-comprobantes-electronicos-web/api/comprobantes/recibidos?ruc=" + ruc + "&periodo=2026&mes=06&dia=0");
                                req3.Headers.Add("Authorization", "Bearer " + token);
                                var res3 = client.SendAsync(req3).Result;
                                Response.Write("<strong>API Status:</strong> " + res3.StatusCode + "<br/>");
                                Response.Write("<textarea style='width:100%;height:300px;'>" + res3.Content.ReadAsStringAsync().Result + "</textarea>");
                            }
                        }
                    } else {
                        string body2 = res2.Content.ReadAsStringAsync().Result;
                        Response.Write("<strong>Login Failed (" + res2.StatusCode + "):</strong><br/>");
                        if (body2.Contains("credenciales")) Response.Write("Credenciales incorrectas. (Intento con clave en texto plano)");
                        else Response.Write("Error desconocido.");
                    }
                } else {
                    Response.Write("<strong>Could not find login form action.</strong>");
                }
            }
        } catch (Exception ex) {
            Response.Write("<strong>Error:</strong> " + ex.Message);
        }
    }
%>
</body>
</html>
