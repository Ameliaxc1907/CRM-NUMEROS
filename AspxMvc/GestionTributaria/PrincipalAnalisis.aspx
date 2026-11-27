<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="PrincipalAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.PrincipalAnalisis" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <style type="text/css">
        .modalLocal {
            position: fixed;
            z-index: 99999;
            height: 100%;
            width: 100%;
            top: 0;
            background-color: Black;
            filter: alpha(opacity=60);
            opacity: 0.6;
            -moz-opacity: 0.8;
        }

        .centerLocal {
            z-index: 100000;
            margin: 300px auto;
            padding: 10px;
            width: 40px;
            background-color: White;
            border-radius: 10px;
            filter: alpha(opacity=80);
            opacity: 1;
            -moz-opacity: 1;
        }

            .centerLocal img {
                /*height: 128px;*/
                width: 20px;
            }

        @font-face {
            font-family: 'code 128';
            src: url(../fonts/code128.ttf) format('truetype');
        }

        .barras {
            font-family: 'code 128';
        }

        .auto-style3 {
            height: 40px;
            width: 57px;
        }

        /*tamaño cuadro de texto forzado*/
        .controlPersonalizado {
            height: 20px;
            font-size: small;
            padding: 0px 0px 4px 0px;
            line-height: 20px;
        }

        .ancholabelPrincipal {
            line-height: 16px;
        }

        div {
            padding: 1px 0;
            margin: 0;
        }
    </style>


    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <script type="text/javascript" src="js/validaciones.js"></script>

    <title><%: Page.Title %></title>

    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <!-- Favicon -->
    <link href="~/assets/img/icon.png" type="image/png" rel="shortcut icon" />
    <!-- Bootstrap Core CSS -->
    <link rel="stylesheet" href="~/assets/css/bootstrap.css" />
    <!-- Template CSS -->
    <%--<link rel="stylesheet" href="../assets/css/animate.css" />--%>
    <link rel="stylesheet" href="~/assets/css/font-awesome.css" />
    <link rel="stylesheet" href="~/assets/css/nexus.css" />
    <link rel="stylesheet" href="~/assets/css/responsive.css" />
    <link rel="stylesheet" href="~/assets/css/custom.css" />
    <!-- Google Fonts-->
    <link href="http://fonts.googleapis.com/css?family=Roboto+Condensed:400,300" rel="stylesheet" type="text/css" />
    <!-- Estilos Propios-->
    <link rel="stylesheet" href="~/EstilosExtras.css" />
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
        <div id="body-bg">
            <div class="col-md-1">
            </div>
            <div class="col-md-11">
                <a href="http://numerosasesoria.com/paginasusuarios/ingresosistema" title="">
                    <img alt="" src="../imagenes/LogoOneee.jpeg" class="auto-style3" /></a>&nbsp;&nbsp;&nbsp;&nbsp;
                            <span class="glyphicon glyphicon-user"></span>
                <asp:Label ID="Label2" runat="server" Font-Size="15px"></asp:Label>
                &nbsp;&nbsp;&nbsp;
                            <a href="http://numerosasesoria.com/paginasusuarios/ingresosistema" title="">Cerrar Sesión</a>
            </div>
            <div class="col-md-12" style="text-align: center">
                <h2>ANALISIS</h2>
            </div>
            <div class="col-md-1">
                 <div class="col-md-12 col-sm-4">
                    <div class="timeline-thumb">
                        <div class="thumb">
                            <asp:ImageButton ID="imgInicio" runat="server" Height="50px" ImageUrl="~/imagenes/inicio.png" Width="50px" OnClick="imgInicio_Click" />
                        </div>
                        <div class="overlay">
                            <div class="timeline-caption">
                                <asp:LinkButton ID="lnkInicio" runat="server" OnClick="lnkInicio_Click">INICIO</asp:LinkButton>

                            </div>
                        </div>
                    </div>
                </div>
                <div class="col-md-12 col-sm-4">
                    <div class="timeline-thumb">
                        <div class="thumb">
                            <asp:ImageButton ID="ImgFlujo" runat="server" Height="50px" ImageUrl="~/imagenes/flujo.png" Width="50px" OnClick="ImgFlujo_Click" />
                        </div>
                        <div class="overlay">
                            <div class="timeline-caption">
                                <asp:LinkButton ID="lnkFlujo" runat="server" OnClick="lnkClientes_Click">FLUJO</asp:LinkButton>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="col-md-12 col-sm-4">
                    <div class="timeline-thumb">
                        <div class="thumb">
                            <asp:ImageButton ID="ImageButton1" runat="server" Height="50px" ImageUrl="~/imagenes/tramites.png" Width="50px" OnClick="imgSeguimientoTramites_Click" />
                        </div>
                        <div class="overlay">
                            <div class="timeline-caption">
                                <asp:LinkButton ID="lnkConsultaTramites" runat="server" OnClick="lnkSeguimientoTramites_Click">SEGUIMIENTO DE TRÁMITES</asp:LinkButton>
                            </div>
                        </div>
                    </div>
                </div>
                <div class="col-md-12 col-sm-4">
                    <div class="timeline-thumb">
                        <div class="thumb">
                            <asp:ImageButton ID="ImageButton2" runat="server" Height="50px" ImageUrl="~/imagenes/serviciosT.png" Width="50px" />
                        </div>
                        <div class="overlay">
                            <div class="timeline-caption">
                                <asp:LinkButton ID="lnkConsultaServ" runat="server">CONSULTA SERVICIOS</asp:LinkButton>

                            </div>
                        </div>
                    </div>
                </div>

            </div>
            <div class="col-md-11" style="background-color: white">
                <asp:Literal ID="ltrPaginas" runat="server"></asp:Literal>
            </div>
            <div class="clearfix "></div>

            <!-- === END CONTENT === -->
            <!-- === BEGIN FOOTER === -->
            <div id="base">
                <div class="container bottom-border padding-vert-30">
                    <div class="row">
                        <!-- Disclaimer -->
                        <!-- End Disclaimer -->
                        <!-- Contact Details -->
                        <!-- End Contact Details -->
                        <!-- Sample Menu -->
                        <!-- End Sample Menu -->
                    </div>
                </div>
            </div>
            <!-- Footer -->
            <div id="footer" class="background-grey noprint">
                <div class="container">
                    <div class="row">
                        <!-- Footer Menu -->
                        <!-- End Footer Menu -->
                        <!-- Copyright -->
                        <div id="copyright" class="col-md-12">
                            <p style="text-align: center">Copyright © <a href="http://www.hospitaliec.com">Hospitali</a> | Design: <a href="http://www.hospitaliec.com" title="Hospitali">Hospitali</a></p>
                        </div>
                        <!-- End Copyright -->
                    </div>
                </div>
            </div>
        </div>
    </form>
</body>
</html>

