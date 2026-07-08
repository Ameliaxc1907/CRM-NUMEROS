namespace STFacturacion.ReportesTelerik
{
    partial class caducaProd
    {
        #region Component Designer generated code
        /// <summary>
        /// Required method for telerik Reporting designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(caducaProd));
            Telerik.Reporting.Drawing.FormattingRule formattingRule1 = new Telerik.Reporting.Drawing.FormattingRule();
            Telerik.Reporting.Drawing.StyleRule styleRule1 = new Telerik.Reporting.Drawing.StyleRule();
            Telerik.Reporting.Drawing.StyleRule styleRule2 = new Telerik.Reporting.Drawing.StyleRule();
            Telerik.Reporting.Drawing.StyleRule styleRule3 = new Telerik.Reporting.Drawing.StyleRule();
            Telerik.Reporting.Drawing.StyleRule styleRule4 = new Telerik.Reporting.Drawing.StyleRule();
            Telerik.Reporting.Drawing.StyleRule styleRule5 = new Telerik.Reporting.Drawing.StyleRule();
            Telerik.Reporting.Drawing.StyleRule styleRule6 = new Telerik.Reporting.Drawing.StyleRule();
            Telerik.Reporting.Drawing.DescendantSelector descendantSelector1 = new Telerik.Reporting.Drawing.DescendantSelector();
            Telerik.Reporting.Drawing.StyleRule styleRule7 = new Telerik.Reporting.Drawing.StyleRule();
            this.sqlDataSource1 = new Telerik.Reporting.SqlDataSource();
            this.pageHeaderSection = new Telerik.Reporting.PageHeaderSection();
            this.pagesPageHeaderTextBox = new Telerik.Reporting.TextBox();
            this.detailSection = new Telerik.Reporting.DetailSection();
            this.productNrTextBox = new Telerik.Reporting.TextBox();
            this.productNameTextBox = new Telerik.Reporting.TextBox();
            this.reportHeaderSection = new Telerik.Reporting.ReportHeaderSection();
            this.companyNameTextBox = new Telerik.Reporting.TextBox();
            this.companyLogoPictureBox = new Telerik.Reporting.PictureBox();
            this.companyDetailsPanel = new Telerik.Reporting.Panel();
            this.productGroupHeaderPanel = new Telerik.Reporting.Panel();
            this.productNrHeaderTextBox = new Telerik.Reporting.TextBox();
            this.productNameHeaderTextBox = new Telerik.Reporting.TextBox();
            this.reportFooterSection = new Telerik.Reporting.ReportFooterSection();
            this.totalTextBox = new Telerik.Reporting.TextBox();
            ((System.ComponentModel.ISupportInitialize)(this)).BeginInit();
            // 
            // sqlDataSource1
            // 
            this.sqlDataSource1.ConnectionString = "DB_9AE444_facturacionAvConnectionString";
            this.sqlDataSource1.Name = "sqlDataSource1";
            this.sqlDataSource1.SelectCommand = resources.GetString("sqlDataSource1.SelectCommand");
            // 
            // pageHeaderSection
            // 
            this.pageHeaderSection.Height = Telerik.Reporting.Drawing.Unit.Cm(0.50000017881393433D);
            this.pageHeaderSection.Items.AddRange(new Telerik.Reporting.ReportItemBase[] {
            this.pagesPageHeaderTextBox});
            this.pageHeaderSection.Name = "pageHeaderSection";
            // 
            // pagesPageHeaderTextBox
            // 
            this.pagesPageHeaderTextBox.Anchoring = ((Telerik.Reporting.AnchoringStyles)((Telerik.Reporting.AnchoringStyles.Top | Telerik.Reporting.AnchoringStyles.Right)));
            this.pagesPageHeaderTextBox.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(14.701203346252441D), Telerik.Reporting.Drawing.Unit.Cm(0D));
            this.pagesPageHeaderTextBox.Name = "pagesPageHeaderTextBox";
            this.pagesPageHeaderTextBox.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(3.2999005317687988D), Telerik.Reporting.Drawing.Unit.Cm(0.49999994039535522D));
            this.pagesPageHeaderTextBox.Style.Font.Bold = false;
            this.pagesPageHeaderTextBox.Style.Font.Name = "Segoe UI";
            this.pagesPageHeaderTextBox.Style.Font.Size = Telerik.Reporting.Drawing.Unit.Point(10D);
            this.pagesPageHeaderTextBox.Style.TextAlign = Telerik.Reporting.Drawing.HorizontalAlign.Right;
            this.pagesPageHeaderTextBox.Value = "Page {[PageNumber]} of {[PageCount]}";
            // 
            // detailSection
            // 
            formattingRule1.Filters.Add(new Telerik.Reporting.Filter("=RowNumber(\'ProductCatalogReport\')%2", Telerik.Reporting.FilterOperator.Equal, "=0"));
            formattingRule1.Style.BackgroundColor = System.Drawing.Color.Gainsboro;
            this.detailSection.ConditionalFormatting.AddRange(new Telerik.Reporting.Drawing.FormattingRule[] {
            formattingRule1});
            this.detailSection.Height = Telerik.Reporting.Drawing.Unit.Cm(0.800000011920929D);
            this.detailSection.Items.AddRange(new Telerik.Reporting.ReportItemBase[] {
            this.productNrTextBox,
            this.productNameTextBox});
            this.detailSection.KeepTogether = false;
            this.detailSection.Name = "detailSection";
            // 
            // productNrTextBox
            // 
            this.productNrTextBox.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(0.00010012308484874666D), Telerik.Reporting.Drawing.Unit.Cm(0D));
            this.productNrTextBox.Name = "productNrTextBox";
            this.productNrTextBox.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(3.3146810531616211D), Telerik.Reporting.Drawing.Unit.Cm(0.800000011920929D));
            this.productNrTextBox.StyleName = "Normal.DetailBody";
            this.productNrTextBox.Value = null;
            // 
            // productNameTextBox
            // 
            this.productNameTextBox.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(3.3149816989898682D), Telerik.Reporting.Drawing.Unit.Cm(0D));
            this.productNameTextBox.Name = "productNameTextBox";
            this.productNameTextBox.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(4.9370613098144531D), Telerik.Reporting.Drawing.Unit.Cm(0.800000011920929D));
            this.productNameTextBox.StyleName = "Normal.DetailBody";
            this.productNameTextBox.Value = null;
            // 
            // reportHeaderSection
            // 
            this.reportHeaderSection.Height = Telerik.Reporting.Drawing.Unit.Cm(4.5008001327514648D);
            this.reportHeaderSection.Items.AddRange(new Telerik.Reporting.ReportItemBase[] {
            this.companyNameTextBox,
            this.companyLogoPictureBox,
            this.companyDetailsPanel,
            this.productGroupHeaderPanel});
            this.reportHeaderSection.Name = "reportHeaderSection";
            // 
            // companyNameTextBox
            // 
            this.companyNameTextBox.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(3.299999475479126D), Telerik.Reporting.Drawing.Unit.Cm(0D));
            this.companyNameTextBox.Name = "companyNameTextBox";
            this.companyNameTextBox.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(14.699901580810547D), Telerik.Reporting.Drawing.Unit.Cm(0.99999988079071045D));
            this.companyNameTextBox.Style.Font.Name = "Segoe UI";
            this.companyNameTextBox.Style.Font.Size = Telerik.Reporting.Drawing.Unit.Point(22D);
            this.companyNameTextBox.Value = null;
            // 
            // companyLogoPictureBox
            // 
            this.companyLogoPictureBox.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(0D), Telerik.Reporting.Drawing.Unit.Cm(0D));
            this.companyLogoPictureBox.MimeType = "image/png";
            this.companyLogoPictureBox.Name = "companyLogoPictureBox";
            this.companyLogoPictureBox.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(3.0000002384185791D), Telerik.Reporting.Drawing.Unit.Cm(3.0008003711700439D));
            this.companyLogoPictureBox.Sizing = Telerik.Reporting.Drawing.ImageSizeMode.ScaleProportional;
            this.companyLogoPictureBox.Style.TextAlign = Telerik.Reporting.Drawing.HorizontalAlign.Center;
            this.companyLogoPictureBox.Style.VerticalAlign = Telerik.Reporting.Drawing.VerticalAlign.Middle;
            this.companyLogoPictureBox.Value = ((object)(resources.GetObject("companyLogoPictureBox.Value")));
            // 
            // companyDetailsPanel
            // 
            this.companyDetailsPanel.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(9.339900016784668D), Telerik.Reporting.Drawing.Unit.Cm(1.0028085708618164D));
            this.companyDetailsPanel.Name = "companyDetailsPanel";
            this.companyDetailsPanel.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(8.6600017547607422D), Telerik.Reporting.Drawing.Unit.Cm(0.00080058095045387745D));
            // 
            // productGroupHeaderPanel
            // 
            this.productGroupHeaderPanel.Items.AddRange(new Telerik.Reporting.ReportItemBase[] {
            this.productNrHeaderTextBox,
            this.productNameHeaderTextBox});
            this.productGroupHeaderPanel.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(0D), Telerik.Reporting.Drawing.Unit.Cm(3.5008003711700439D));
            this.productGroupHeaderPanel.Name = "productGroupHeaderPanel";
            this.productGroupHeaderPanel.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(18D), Telerik.Reporting.Drawing.Unit.Cm(0.99999982118606567D));
            this.productGroupHeaderPanel.Style.BorderStyle.Bottom = Telerik.Reporting.Drawing.BorderType.Solid;
            this.productGroupHeaderPanel.Style.BorderStyle.Top = Telerik.Reporting.Drawing.BorderType.Solid;
            this.productGroupHeaderPanel.Style.BorderWidth.Default = Telerik.Reporting.Drawing.Unit.Pixel(2D);
            this.productGroupHeaderPanel.StyleName = "";
            // 
            // productNrHeaderTextBox
            // 
            this.productNrHeaderTextBox.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(0.00010012308484874666D), Telerik.Reporting.Drawing.Unit.Cm(0D));
            this.productNrHeaderTextBox.Name = "productNrHeaderTextBox";
            this.productNrHeaderTextBox.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(3.3146817684173584D), Telerik.Reporting.Drawing.Unit.Cm(0.9999997615814209D));
            this.productNrHeaderTextBox.StyleName = "Normal.TableHeader";
            this.productNrHeaderTextBox.Value = "Product No.";
            // 
            // productNameHeaderTextBox
            // 
            this.productNameHeaderTextBox.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(3.3149833679199219D), Telerik.Reporting.Drawing.Unit.Cm(0D));
            this.productNameHeaderTextBox.Name = "productNameHeaderTextBox";
            this.productNameHeaderTextBox.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(4.9371604919433594D), Telerik.Reporting.Drawing.Unit.Cm(0.9999997615814209D));
            this.productNameHeaderTextBox.StyleName = "Normal.TableHeader";
            this.productNameHeaderTextBox.Value = "Product";
            // 
            // reportFooterSection
            // 
            this.reportFooterSection.Height = Telerik.Reporting.Drawing.Unit.Cm(0.800000011920929D);
            this.reportFooterSection.Items.AddRange(new Telerik.Reporting.ReportItemBase[] {
            this.totalTextBox});
            this.reportFooterSection.Name = "reportFooterSection";
            this.reportFooterSection.Style.BackgroundColor = System.Drawing.Color.Gainsboro;
            // 
            // totalTextBox
            // 
            this.totalTextBox.Location = new Telerik.Reporting.Drawing.PointU(Telerik.Reporting.Drawing.Unit.Cm(0D), Telerik.Reporting.Drawing.Unit.Cm(0D));
            this.totalTextBox.Name = "totalTextBox";
            this.totalTextBox.Size = new Telerik.Reporting.Drawing.SizeU(Telerik.Reporting.Drawing.Unit.Cm(18D), Telerik.Reporting.Drawing.Unit.Cm(0.800000011920929D));
            this.totalTextBox.Style.Font.Bold = true;
            this.totalTextBox.Style.Font.Name = "Segoe UI";
            this.totalTextBox.Style.Font.Size = Telerik.Reporting.Drawing.Unit.Point(9D);
            this.totalTextBox.StyleName = "Report.GroupFooter";
            this.totalTextBox.Value = "TOTAL: {} products";
            // 
            // caducaProd
            // 
            this.DataSource = this.sqlDataSource1;
            this.Items.AddRange(new Telerik.Reporting.ReportItemBase[] {
            this.pageHeaderSection,
            this.detailSection,
            this.reportHeaderSection,
            this.reportFooterSection});
            this.Name = "ProductCatalogReport";
            this.PageSettings.Landscape = false;
            this.PageSettings.Margins = new Telerik.Reporting.Drawing.MarginsU(Telerik.Reporting.Drawing.Unit.Inch(0.5D), Telerik.Reporting.Drawing.Unit.Inch(0.5D), Telerik.Reporting.Drawing.Unit.Inch(0.5D), Telerik.Reporting.Drawing.Unit.Inch(0.5D));
            this.PageSettings.PaperKind = System.Drawing.Printing.PaperKind.A4;
            styleRule1.Selectors.AddRange(new Telerik.Reporting.Drawing.ISelector[] {
            new Telerik.Reporting.Drawing.TypeSelector(typeof(Telerik.Reporting.TextItemBase)),
            new Telerik.Reporting.Drawing.TypeSelector(typeof(Telerik.Reporting.HtmlTextBox))});
            styleRule1.Style.Padding.Left = Telerik.Reporting.Drawing.Unit.Point(2D);
            styleRule1.Style.Padding.Right = Telerik.Reporting.Drawing.Unit.Point(2D);
            styleRule2.Selectors.AddRange(new Telerik.Reporting.Drawing.ISelector[] {
            new Telerik.Reporting.Drawing.TypeSelector(typeof(Telerik.Reporting.TextItemBase)),
            new Telerik.Reporting.Drawing.TypeSelector(typeof(Telerik.Reporting.HtmlTextBox))});
            styleRule2.Style.Font.Name = "Segoe UI";
            styleRule2.Style.Padding.Left = Telerik.Reporting.Drawing.Unit.Point(4D);
            styleRule2.Style.Padding.Right = Telerik.Reporting.Drawing.Unit.Point(4D);
            styleRule3.Selectors.AddRange(new Telerik.Reporting.Drawing.ISelector[] {
            new Telerik.Reporting.Drawing.StyleSelector(typeof(Telerik.Reporting.TextBox), "Report.GroupHeader")});
            styleRule3.Style.Font.Bold = true;
            styleRule3.Style.Font.Name = "Cambria";
            styleRule3.Style.Font.Size = Telerik.Reporting.Drawing.Unit.Point(20D);
            styleRule3.Style.Padding.Bottom = Telerik.Reporting.Drawing.Unit.Cm(0.20000000298023224D);
            styleRule3.Style.VerticalAlign = Telerik.Reporting.Drawing.VerticalAlign.Bottom;
            styleRule4.Selectors.AddRange(new Telerik.Reporting.Drawing.ISelector[] {
            new Telerik.Reporting.Drawing.StyleSelector(typeof(Telerik.Reporting.TextBox), "Report.SubGroupHeader")});
            styleRule4.Style.BorderStyle.Top = Telerik.Reporting.Drawing.BorderType.Solid;
            styleRule4.Style.BorderWidth.Default = Telerik.Reporting.Drawing.Unit.Pixel(1D);
            styleRule4.Style.Font.Bold = true;
            styleRule4.Style.Font.Name = "Arial";
            styleRule4.Style.Font.Size = Telerik.Reporting.Drawing.Unit.Point(11D);
            styleRule4.Style.VerticalAlign = Telerik.Reporting.Drawing.VerticalAlign.Middle;
            styleRule5.Selectors.AddRange(new Telerik.Reporting.Drawing.ISelector[] {
            new Telerik.Reporting.Drawing.StyleSelector(typeof(Telerik.Reporting.TextBox), "Normal.TableHeader")});
            styleRule5.Style.Font.Bold = false;
            styleRule5.Style.Font.Name = "Segoe UI Semibold";
            styleRule5.Style.Font.Size = Telerik.Reporting.Drawing.Unit.Point(11D);
            styleRule5.Style.Padding.Left = Telerik.Reporting.Drawing.Unit.Point(2D);
            styleRule5.Style.Padding.Right = Telerik.Reporting.Drawing.Unit.Point(2D);
            styleRule5.Style.VerticalAlign = Telerik.Reporting.Drawing.VerticalAlign.Middle;
            descendantSelector1.Selectors.AddRange(new Telerik.Reporting.Drawing.ISelector[] {
            new Telerik.Reporting.Drawing.TypeSelector(typeof(Telerik.Reporting.Report)),
            new Telerik.Reporting.Drawing.StyleSelector(typeof(Telerik.Reporting.ReportItem), "Normal.DetailBody")});
            styleRule6.Selectors.AddRange(new Telerik.Reporting.Drawing.ISelector[] {
            descendantSelector1});
            styleRule6.Style.Font.Name = "Arial";
            styleRule6.Style.Font.Size = Telerik.Reporting.Drawing.Unit.Point(11D);
            styleRule6.Style.VerticalAlign = Telerik.Reporting.Drawing.VerticalAlign.Middle;
            styleRule7.Selectors.AddRange(new Telerik.Reporting.Drawing.ISelector[] {
            new Telerik.Reporting.Drawing.StyleSelector(typeof(Telerik.Reporting.TextItemBase), "Report.GroupFooter")});
            styleRule7.Style.Font.Name = "Arial";
            styleRule7.Style.Font.Size = Telerik.Reporting.Drawing.Unit.Point(8D);
            styleRule7.Style.VerticalAlign = Telerik.Reporting.Drawing.VerticalAlign.Middle;
            this.StyleSheet.AddRange(new Telerik.Reporting.Drawing.StyleRule[] {
            styleRule1,
            styleRule2,
            styleRule3,
            styleRule4,
            styleRule5,
            styleRule6,
            styleRule7});
            this.Width = Telerik.Reporting.Drawing.Unit.Cm(18.001203536987305D);
            ((System.ComponentModel.ISupportInitialize)(this)).EndInit();

        }
        #endregion

        private Telerik.Reporting.SqlDataSource sqlDataSource1;
        private Telerik.Reporting.PageHeaderSection pageHeaderSection;
        private Telerik.Reporting.TextBox pagesPageHeaderTextBox;
        private Telerik.Reporting.DetailSection detailSection;
        private Telerik.Reporting.TextBox productNrTextBox;
        private Telerik.Reporting.TextBox productNameTextBox;
        private Telerik.Reporting.ReportHeaderSection reportHeaderSection;
        private Telerik.Reporting.TextBox companyNameTextBox;
        private Telerik.Reporting.PictureBox companyLogoPictureBox;
        private Telerik.Reporting.Panel companyDetailsPanel;
        private Telerik.Reporting.Panel productGroupHeaderPanel;
        private Telerik.Reporting.TextBox productNrHeaderTextBox;
        private Telerik.Reporting.TextBox productNameHeaderTextBox;
        private Telerik.Reporting.ReportFooterSection reportFooterSection;
        private Telerik.Reporting.TextBox totalTextBox;
    }
}