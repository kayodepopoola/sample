using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace sample
{
    public partial class frmMain : Form
    {
        public static string appname = "accounting";
        public static string documentHome = "c:\\users\\public\\documents\\olapconsulting\\" + appname + "\\doc";
        public static string AppID, AppPassword, UserID, UserPassword;
        public static string Organization, AddressLine10, AddressLine20, AddressLine30;
        public static string Phone, emailAddress, webSite, mailID, mailPassword, confirm;

        private void frmMain_Load(object sender, EventArgs e)
        {
            sbr.Items[0].Text = "User ID->";
            sbr.Items[1].Text = "|Database->";
            sbr.Items[2].Text = "|Date->" + DateTime.Now.ToShortDateString();
            sbr.Items[3].Text = "|RDBMS->SQLServer";

        }

        public static string datasource, database, cnString;
        public static string strErrorLog;
        private bool blnConnected;
        public static void DisplayHelp(string helpFile)
        {
            string url;
            url = documentHome + "\\HelpPages\\" + helpFile + ".html";
            if (File.Exists(url))
            {
                Process.Start(url);
            }
            else
            {
                MessageBox.Show("Can't find this help file: \n" + url);
            }
        }
        private bool GetInitialData()
        {
            ParameterClass dReturn;
            DataL xyz;
            bool blnFound = true;
            string sFileName, strLine, sDir;
            string[] arrLine;
            blnConnected = false;
            sDir = "C:\\Users\\Public\\Documents\\olapconsulting\\accounting\\doc";
            sFileName = sDir;
            if (!Microsoft.VisualBasic.FileIO.FileSystem.DirectoryExists(documentHome))
            {
                blnFound = false;
                MessageBox.Show("Can't find this directory: \n" + documentHome);
                return blnFound;
            }
            sFileName += "\\sLogin.txt";
            if (File.Exists(sFileName))
            {
                strLine = File.ReadAllText(sFileName);
                arrLine = strLine.Split(',');
                if (arrLine.GetLength(0) == 4)
                {
                    datasource = arrLine[0];
                    UserID = arrLine[1];
                    UserPassword = arrLine[2];
                    database = arrLine[3];
                    cnString = "Data Source=" + datasource;
                    cnString += ";User ID=" + UserID;
                    cnString += ";Password=" + UserPassword;
                    cnString += ";Database=" + database;
                    xyz = new DataL();
                    dReturn = new ParameterClass();
                    xyz.cnString = cnString;
                    xyz.LogFile = strErrorLog;
                    dReturn = xyz.GetAppID();
                    if (dReturn.error)
                    {
                        blnFound = false;
                        MessageBox.Show("Can't initialize: see the error log. ");
                    }
                    else
                    {
                        if (dReturn.DataTableRecords.Rows.Count == 1)
                        {
                            AppID = dReturn.DataTableRecords.Rows[0]["dUserID"].ToString();
                            AppPassword = dReturn.DataTableRecords.Rows[0]["dPassword"].ToString();
                            cnString = "Data Source=" + datasource;
                            cnString += ";User ID=" + AppID;
                            cnString += ";Password=" + AppPassword;
                            cnString += ";Database=" + database;

                            GetHeader();

                        }
                        else
                        {
                            blnFound = false;
                            MessageBox.Show("No unique application ID.");
                        }
                    }
                }
                else
                {
                    blnFound = false;
                    MessageBox.Show("Invalid logon file: " + sFileName);
                }
            }
            else
            {
                blnFound = false;
                MessageBox.Show("Can't locate logon file: " + sFileName);
            }
            return blnFound;
        }
        private void GetHeader()
        {
            DataL xyz = new DataL();
            xyz.cnString = cnString;
            xyz.LogFile = strErrorLog;
            ParameterClass inputData = new ParameterClass();
            ParameterClass returnValue = new ParameterClass();
            inputData.module = "GetHeader";
            inputData.primaryFields.Clear();
            inputData.primaryFieldValues.Clear();
            inputData.primaryFields.AddRange(new string[] { "@lPhrase" });
            inputData.primaryFieldValues.AddRange(new string[] { "alpha2$" });
            returnValue = xyz.Rows4Function(inputData);
            if (!returnValue.error)
            {
                Organization = returnValue.DataTableRecords.Rows[0]["dName"].ToString();
                AddressLine10 = returnValue.DataTableRecords.Rows[0]["dAddr1"].ToString();
                AddressLine20 = returnValue.DataTableRecords.Rows[0]["dAddr2"].ToString();
                AddressLine30 = returnValue.DataTableRecords.Rows[0]["dAddr3"].ToString();
                emailAddress = returnValue.DataTableRecords.Rows[0]["email"].ToString();
                webSite = returnValue.DataTableRecords.Rows[0]["website"].ToString();
                Phone = returnValue.DataTableRecords.Rows[0]["Phone"].ToString();
                //   expirationdate = DateTime.Parse(returnValue.DataTableRecords.Rows[0]["dExpiryDate"].ToString());                
                confirm = returnValue.DataTableRecords.Rows[0]["blnConfirm"].ToString();
                mailID = returnValue.DataTableRecords.Rows[0]["mailID"].ToString();
                mailPassword = returnValue.DataTableRecords.Rows[0]["mailPassword"].ToString();
            }
        }
        public frmMain()
        {
            InitializeComponent();
        }
    }
}
