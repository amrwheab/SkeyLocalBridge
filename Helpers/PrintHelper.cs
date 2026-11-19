using System.Data;
using Stimulsoft.Base.Drawing;
using Stimulsoft.Report;
using Stimulsoft.Report.Components;
using Stimulsoft.Report.CrossTab;
using Stimulsoft.Report.Dictionary;

namespace SaaSLocalBridge.Helpers
{
    public class PrintHelper
    {
        private const string StimulsoftLicenseKey =
            "6vJhGtLLLz2GNviWmUTrhSqnOItdDwjBylQzQcAOiHmdVlQak8bQq2qNxpmgTY0FXgcdN4b6ZJI7vUKHxLxtKwvhqz" +
            "oXfmd+TtSYmu3qPVHPVbsbqcjV8vQXucJniGHJ4BtO5lxjJpHzXCSGn/M1fvvWIO2nfiWHoyQBiHlqxYfsNaxBUm6z" +
            "L5RFc7Xory2cPJwA1r+3aeHEu4VUrWUD9l7ubfPzKPrFnc6H3znf0L1y0Cg/YrIXfc/pt1iZ6W39bQnu9vPZjlbi08" +
            "+OrMOAK06QC2JdTyMfKeBvX4t/YsYI79O4x1nuBkxHCHdGET+hhNI9+2hfh0C+7QbxSNBYz9rRWQXQKtoeohEKGOPZ" +
            "2gYj5dNwQa9ybVbNyC3Vtw2t2MB7dVwbaRsogAVfs+SoiUoatptgc9PBsmYdVd5xOoMEU4ieMdXaEOvcbiPZHiMdXc" +
            "HYAZB02v9QdA/AkN68e6XL6ujqy2KSOs4CMiU2CRGGe/RaVhEH4rjGSyljd2/lheV/XkIAYe6cmwJsBHqb1Bw8jgUe" +
            "S6kn0iVqYF9ykegQgc5upp1xVCemQxt7nYVcl2dGZLjmThHzzAzmyu3N3Q==";

        public static StiReport GetReport(string ReportName, List<KeyValuePair<string, dynamic>>? inputs = null, dynamic? labels = null,
            string? currentUserLanguage = null, string? PathName = null)
        {
            Stimulsoft.Base.StiLicense.Key = StimulsoftLicenseKey;
            var report = StiReport.CreateNewReport();
            string path = "";
            var reportFileName = ReportName.EndsWith(".mrt", StringComparison.OrdinalIgnoreCase)
                ? ReportName
                : $"{ReportName}.mrt";
            path = Path.Combine(Directory.GetCurrentDirectory(), "StaticFiles/Reports", reportFileName);
            if (PathName != null && PathName != "")
            {

                path = Path.Combine(PathName, reportFileName);
                bool Exists = File.Exists(path);
                if (!Exists)
                {
                    path = Path.Combine(Directory.GetCurrentDirectory(), "StaticFiles/Reports", reportFileName);
                }
            }



            report.Load(path);


            // get  Report Connection string
            //var connectionError = false;
            //string? connectionString = null;
            //try
            //{
            //    IConfigurationBuilder configurationBuilder = new ConfigurationBuilder();
            //    configurationBuilder.AddJsonFile("appsettings.json");
            //    Microsoft.Extensions.Configuration.IConfiguration configuration = configurationBuilder.Build();
            //    //var serviceCollection = new Microsoft.Extensions.DependencyInjection.ServiceCollection();
            //    connectionString = configuration.GetSection("ApplicationSettings:Report_Connection").Value + "/" + configuration.GetSection("ApplicationSettings:Database_Name").Value;

            //}
            //catch (System.Exception)
            //{
            //    connectionError = true;
            //}

            //if (!connectionError && !string.IsNullOrEmpty(connectionString))
            //{
            //    //((StiSqlDatabase)report.Dictionary.Databases[0]).ConnectionString = connectionString;

            //    StiMongoDbDatabase mongdb = (StiMongoDbDatabase)report.Dictionary.Databases["MongoDB"];
            //    if (mongdb != null) mongdb.ConnectionString = connectionString;
            //}

            if (!string.IsNullOrEmpty(currentUserLanguage) && currentUserLanguage.Contains("fr"))
                report.Culture = "fr-FR";
            else if (!string.IsNullOrEmpty(currentUserLanguage) && currentUserLanguage.Contains("tr"))
                report.Culture = "tr-TR";
            else if (!string.IsNullOrEmpty(currentUserLanguage) && currentUserLanguage.Contains("ms"))
                report.Culture = "ms-MY";
            else
                report.Culture = "en-Us";

            #region old code
            for (int i = 0; i < report.Pages.Count; i++)
            {
                if (currentUserLanguage == "ar")
                {
                    report.Pages[i].RightToLeft = true;
                }
                foreach (dynamic component in report.Pages[i].GetComponents())
                {
                    double MainWidth = 0;
                    if (report.Pages[i].Columns > 0)
                        MainWidth = report.Pages[i].Width / report.Pages[i].Columns;
                    else
                        MainWidth = report.Pages[i].Width;

                    //--------------------------------------
                    if (component is StiDataBand)
                    {
                        if (component.Columns > 0)
                        {
                            MainWidth = MainWidth / component.Columns;
                        }
                    }
                    //--------------------------------------
                    if (component is StiDataBand)
                    {
                        if (currentUserLanguage == "ar")
                        {
                            component.RightToLeft = true;
                        }
                    }
                    //--------------------------------------
                    if (component.ToolboxCategory.ToString() == "Bands")
                    {

                        StiBand? band = report.GetComponentByName(component.Name) as StiBand;
                        if (band is null)
                            continue;
                        //if (component.Name == "ReportHeader")
                        //    band.Enabled = enableReportHeader;

                        //// Translate and rotate reports
                        foreach (dynamic txt in band.GetComponents())
                        {
                            if (txt is StiText || txt is StiCheckBox)
                            {
                                if ((!string.IsNullOrEmpty(txt.Alias) || txt.Alias != "") && labels != null)
                                {
                                    string? value = labels![txt.Alias];
                                    if (!string.IsNullOrEmpty(value))
                                    {
                                        txt.Text = value;
                                    }
                                }
                                if (currentUserLanguage == "ar")/*dir == "rtl"*/
                                {
                                    txt.Left = MainWidth - (txt.Left + txt.Width);
                                    if (txt is StiText && txt.HorAlignment == StiTextHorAlignment.Left)
                                        txt.HorAlignment = StiTextHorAlignment.Right;
                                }
                            }
                            if (txt is StiCrossTab)
                            {
                                if (currentUserLanguage == "ar")
                                {
                                    txt.Left = MainWidth - (txt.Left + txt.Width);
                                    if (txt is StiText && txt.HorAlignment == StiTextHorAlignment.Left)
                                        txt.HorAlignment = StiTextHorAlignment.Right;
                                }
                            }

                        }
                    }
                    //--------------------------------------
                    //----------------------------------------
                }

            }
            //report.Compile();
            #endregion
            if (inputs != null)
            {
                foreach (var input in inputs)
                {
                    report[input.Key] = input.Value;
                }
            }
            return report;
        }


        public static dynamic GetMyReport(string ReportName, string[] TableName, dynamic List, List<KeyValuePair<string, dynamic>>? inputs = null,
            dynamic? labels = null, string? currentUserLanguage = null, bool IsBackendPrint = false, string? PathName = null)
        {
            var report = GetReport(ReportName, inputs, labels, currentUserLanguage, PathName);
            DataSet ds = new DataSet();
            ds.DataSetName = "DynamicDataSource";

            int i = 0;
            foreach (var item in List)
            {
                DataTable Listdt = new DataTable();
                Listdt.TableName = TableName[i];
                if (item != null)
                {
                    foreach (var item2 in item)
                    {
                        if (item2 != null)
                        {
                            DataRow ListRow = Listdt.NewRow();
                            foreach (var property in item2.GetType().GetProperties())
                            {
                                if (!Listdt.Columns.Contains(property.Name))
                                {
                                    Listdt.Columns.Add(property.Name);
                                }
                                ListRow[property.Name] = property.GetValue(item2, null);
                            }
                            Listdt.Rows.Add(ListRow);
                        }
                    }
                }
                ds.Tables.Add(Listdt);
                i++;
            }
            report.Dictionary.Clear();
            report.RegData(ds);
            report.Dictionary.Synchronize();
            report.Render(false);
            if (IsBackendPrint)
                return report;
            else
                return report.SaveDocumentJsonToString();
        }
    }
}
