using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace sample
{
    public class DataL
    {
        public string cnString;
        public string LogFile;
        private string LogMessage;
        private string[] queryTexts;
        public DataL()
        {
            queryTexts = new string[5];
            queryTexts[0] = "select * from ";
            queryTexts[1] = "select * from SInvoiceHeader where customerID = @customerID ";
            queryTexts[2] = "select * from SInvoiceHeader where customerID = @customerID ";
            queryTexts[3] = "select * from SInvoiceHeader where customerID = @customerID ";
            queryTexts[4] = "select * from SInvoiceHeader where customerID = @customerID ";
        }

        private void LogEvent(string msg, string module)
        {
            LogMessage = "\n" + DateTime.Now.ToString() + "\n";
            LogMessage += module + ": \n";
            LogMessage += msg;
            File.AppendAllText(LogFile, LogMessage);
        }

        private string GetFields(List<string> fields)
        {
            string fieldList = "";
            for (int i = 0; i < fields.Count; i++)
            {
                if (fieldList.Trim().Length == 0)
                    fieldList = fields[i];
                else
                    fieldList += "," + fields[i];
            }
            return fieldList;
        }
        private string GetPredicate(string action, List<string> fields, string concat)
        {
            string query = "";
            for (int i = 0; i < fields.Count; i++)
            {
                switch (action)
                {
                    case "insert":
                        if (query.Trim().Length == 0)
                            query = "@" + fields[i];
                        else
                            query += ",@" + fields[i];
                        break;
                    case "update":
                        if (query.Trim().Length == 0)
                            query = fields[i] + " = @" + fields[i];
                        else
                            query += concat + fields[i] + " = @" + fields[i];
                        break;
                }
            }
            return query;
        }
        public ParameterClass UpdateDBOne(ParameterClass inputData, string action)
        {
            SqlDataReader rd;
            ParameterClass returnValue = new ParameterClass();
            string query = "";
            switch (action)
            {
                case "insert":
                    query = GetPredicate("insert", inputData.fields, "");
                    query = "insert into " + inputData.table + " values (" + query + ")";
                    break;
                case "delete":
                    query = GetPredicate("update", inputData.primaryFields, " and ");
                    query = "delete from " + inputData.table + " where " + query;
                    break;
                case "update":
                    query = GetPredicate("update", inputData.fields, ",");
                    query = "update " + inputData.table + " set " + query;
                    query += " WHERE " + GetPredicate("update", inputData.primaryFields, " and ");
                    break;
            }
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                switch (action)
                {
                    case "insert":
                        for (int i = 0; i < inputData.fields.Count; i++)
                        {
                            cmd.Parameters.AddWithValue("@" + inputData.fields[i], inputData.fieldValues[i]);
                        }
                        break;
                    case "update":
                        // add update fields values
                        for (int i = 0; i < inputData.fields.Count; i++)
                        {
                            cmd.Parameters.AddWithValue("@" + inputData.fields[i], inputData.fieldValues[i]);
                        }

                        // add where fields values
                        for (int i = 0; i < inputData.primaryFields.Count; i++)
                        {
                            cmd.Parameters.AddWithValue("@" + inputData.primaryFields[i], inputData.primaryFieldValues[i]);
                        }
                        break;
                    case "delete":
                        for (int i = 0; i < inputData.primaryFields.Count; i++)
                        {
                            cmd.Parameters.AddWithValue("@" + inputData.primaryFields[i], inputData.primaryFieldValues[i]);
                        }
                        break;
                }
                cn.Open();
                returnValue.rowCount = cmd.ExecuteNonQuery();
                if (action == "insert" && inputData.getNextID)
                {
                    cmd.CommandText = "select @@IDENTITY as dNextID";
                    rd = cmd.ExecuteReader();
                    if (rd.Read())
                    {
                        returnValue.nextID = int.Parse(rd.GetString(0));
                    }
                    else
                    {
                        returnValue.nextID = int.Parse("0");
                    }
                }
                returnValue.error = false;
                cn.Close();
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, action);
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass InsertMany(ParameterClass inputData)
        {
            string sqlQuery = "";
            ParameterClass returnValue = new ParameterClass();
            int columnCount = inputData.fields.Count;
            int rowCount = (inputData.fieldValues.Count) / columnCount;
            string query = "";
            query = GetPredicate("insert", inputData.fields, "");
            query = "insert into " + inputData.table + " values (" + query + ")";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cn.Open();
                if (inputData.deleteFirst)
                {
                    sqlQuery = "delete from " + inputData.table;
                    cmd.CommandText = sqlQuery;
                    cmd.ExecuteNonQuery();
                }
                cmd.CommandText = query;
                for (int i = 0; i < rowCount; i++)
                {
                    cmd.Parameters.Clear();
                    for (int j = 0; j < columnCount; j++)
                    {
                        cmd.Parameters.AddWithValue("@" + inputData.fields[j], inputData.fieldValues[i * columnCount + j]);
                    }
                    returnValue.rowCount += cmd.ExecuteNonQuery();
                }
                cn.Close();
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "InsertMany");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass UpdateMany(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            int columnCount = inputData.fields.Count + inputData.primaryFields.Count;
            int rowCount = inputData.fieldValues.Count / columnCount;
            string query = "";
            List<String> combinedFields = new List<string>();
            combinedFields.AddRange(inputData.primaryFields);
            combinedFields.AddRange(inputData.fields);
            query = GetPredicate("update", inputData.fields, ",");
            query = "update " + inputData.table + " set " + query;
            query += " WHERE " + GetPredicate("update", inputData.primaryFields, " and ");
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                for (int i = 0; i < rowCount; i++)
                {
                    cmd.Parameters.Clear();
                    for (int j = 0; j < columnCount; j++)
                    {
                        cmd.Parameters.AddWithValue("@" + combinedFields[j], inputData.fieldValues[i * columnCount + j]);
                    }
                    returnValue.rowCount += cmd.ExecuteNonQuery();
                }
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "UpdateMany");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass DeleteMany(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            int columnCount = inputData.primaryFields.Count;
            int rowCount = (inputData.primaryFieldValues.Count) / columnCount;
            string query = "";
            query = GetPredicate("update", inputData.primaryFields, " and ");
            query = "delete from " + inputData.table + " where " + query;
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                for (int i = 0; i < rowCount; i++)
                {
                    cmd.Parameters.Clear();
                    for (int j = 0; j < columnCount; j++)
                    {
                        cmd.Parameters.AddWithValue("@" + inputData.primaryFields[j], inputData.primaryFieldValues[i * columnCount + j]);
                    }
                    returnValue.rowCount += cmd.ExecuteNonQuery();
                }
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "DeleteMany");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass Rows4Function(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            string fields = GetFields(inputData.primaryFields);
            string query = "select * from dbo." + inputData.module + "(" + fields + ")";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                for (int i = 0; i < inputData.primaryFields.Count; i++)
                {
                    cmd.Parameters.AddWithValue(inputData.primaryFields[i], inputData.primaryFieldValues[i]);
                }
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(returnValue.DataTableRecords);
                returnValue.rowCount = returnValue.DataTableRecords.Rows.Count;
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "Rows4Function");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass RunCode(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = inputData.module;
                if (inputData.primaryFields.Count > 0)
                {
                    for (int i = 0; i < inputData.primaryFieldValues.Count; i++)
                    {
                        cmd.Parameters.AddWithValue("@" + inputData.primaryFields[i], inputData.primaryFieldValues[i]);
                    }
                }
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "RunCode");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass FindRecord(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            string fields = GetFields(inputData.primaryFields);
            string query = "select " + fields + " from " + inputData.table;
            query += " where " + GetPredicate("update", inputData.primaryFields, " and ");
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                for (int i = 0; i < inputData.primaryFields.Count; i++)
                {
                    cmd.Parameters.AddWithValue("@" + inputData.primaryFields[i], inputData.primaryFieldValues[i]);
                }
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(returnValue.DataTableRecords);
                if (returnValue.DataTableRecords.Rows.Count == 1)
                    returnValue.found = true;
                else
                    returnValue.found = false;
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "FindRecord");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass SelectOne(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            string fields = GetFields(inputData.fields);
            string query = "select " + fields + " from " + inputData.table;
            query += " where " + GetPredicate("update", inputData.primaryFields, " and ");
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                for (int i = 0; i < inputData.primaryFields.Count; i++)
                {
                    cmd.Parameters.AddWithValue("@" + inputData.primaryFields[i], inputData.primaryFieldValues[i]);
                }
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(returnValue.DataTableRecords);
                returnValue.rowCount = returnValue.DataTableRecords.Rows.Count;
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "SelectOne");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass SelectMany(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            string query, fields;
            query = "";
            fields = "";
            if (inputData.fields.Count > 1)
            {
                fields = GetFields(inputData.fields);
                query = "select " + fields + " from " + inputData.table;
                query += " order by " + inputData.orderBy;
            }
            else
            {
                query = "select * from " + inputData.table;
                query += " order by " + inputData.orderBy;
            }
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(returnValue.DataTableRecords);
                returnValue.rowCount = returnValue.DataTableRecords.Rows.Count;
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "SelectMany");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass SelectListItems(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            return returnValue;
        }
        public ParameterClass GetAppID()
        {
            ParameterClass returnValue = new ParameterClass();
            string query = "select lID, CONVERT(varchar, decryptbypassphrase('alpha2$', dUserID,0)) as dUserID,";
            query += "CONVERT(varchar, decryptbypassphrase('alpha2$', dPassword,0)) as dPassword";
            query += " from dAppID";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(returnValue.DataTableRecords);
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetAppID");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass ChangeAppPassword(string pwd)
        {
            string sSQL;
            ParameterClass returnValue = new ParameterClass();
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cn.Open();
                sSQL = "alter login admin with password = '" + pwd + "'";
                cmd.CommandText = sSQL;
                cmd.ExecuteNonQuery();
                sSQL = "update dAppID set ";
                sSQL += "dPassword = ENCRYPTBYPASSPHRASE('alpha2$','" + pwd + "',0)";
                cmd.CommandText = sSQL;
                cmd.ExecuteNonQuery();
                cn.Close();
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "changeAppPassword");
                returnValue.error = true;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass GetUserIDStaff(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            string query = "select StaffID,";
            query += "CONVERT(varchar, decryptbypassphrase('alpha2$', dPassword,0)) as dPassword";
            query += ",FirstName,LastName";
            query += " from staffUsers where StaffID = @StaffID";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cmd.Parameters.AddWithValue("@" + inputData.primaryFields[0], inputData.primaryFieldValues[0]);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(returnValue.DataTableRecords);
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetUserIDStaff");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass ChangeSelfServicePWD(string dStaffID, string dPassword)
        {
            ParameterClass returnValue = new ParameterClass();
            string query = "update staff set dPassword = ";
            query += "ENCRYPTBYPASSPHRASE('alpha2$','" + dPassword;
            query += "',0) where StaffID = @StaffID";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cn.Open();
                cmd.CommandText = query;
                cmd.Parameters.AddWithValue("@StaffID", dStaffID);
                returnValue.rowCount = cmd.ExecuteNonQuery();
                cn.Close();
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "ChangeSelfServicePWD");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }

        public ParameterClass updateSettings(string id, string pwd)
        {
            string sSQL;
            sSQL = "update appSettings set ";
            sSQL += " mailID = '" + id + "'";
            sSQL += ", mailPassword = ENCRYPTBYPASSPHRASE('alpha2$','" + pwd + "',0)";
            ParameterClass returnValue = new ParameterClass();
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cn.Open();
                cmd.CommandText = sSQL;
                cmd.ExecuteNonQuery();
                cn.Close();
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "updateSettings");
                returnValue.error = true;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass GetRecordCount(ParameterClass inputData)
        {
            ParameterClass returnValue = new ParameterClass();
            try
            {
                string query, sCount;
                query = "select count(*) as dCount from " + inputData.table;
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(returnValue.DataTableRecords);
                sCount = returnValue.DataTableRecords.Rows[0]["dCount"].ToString();
                returnValue.rowCount = int.Parse(sCount);
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetRecordCount");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public ParameterClass GetExpiration()
        {
            ParameterClass returnValue = new ParameterClass();
            string query;
            query = "declare @finalDate datetime" + "\n";
            query += "select @finalDate =(" + "\n";
            query += "select convert(varchar, DECRYPTBYPASSPHRASE('alpha2$',dExpiryDate,0))" + "\n";
            query += " FROM appSettings)" + "\n";
            query += " select DATEDIFF(d,getdate(),@finalDate) as dDays" + "\n";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(returnValue.DataTableRecords);
                returnValue.rowCount = returnValue.DataTableRecords.Rows.Count;
                returnValue.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetExpiration");
                returnValue.error = true;
                returnValue.DataTableRecords = null;
                returnValue.errorMessages.Add(ex.Message);
            }
            return returnValue;
        }
        public DataTable FillInvoiceGrid(string AccountID, int dChoice)
        {
            string query = "";
            DataTable dRecords = new DataTable();
            if (dChoice == 1)
            {
                query = "select InvoiceNo,InvoiceDate,Receivable " +
                    "from SInvoiceHeader  where Processed = 'y' and Paid = 'n' " +
                    "and CustomerID = @AccountID";
            }
            else
            {
                query = "select InvoiceNo,InvoiceDate,Payable " +
                    "from PInvoiceHeader  where Processed = 'y' and Paid = 'n'  " +
                    "and SupplierID = @AccountID";
            }
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlDataAdapter da = new SqlDataAdapter();
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                da.SelectCommand = cmd;
                cmd.Parameters.AddWithValue("AccountID", AccountID);
                da.Fill(dRecords);
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "FillInvoiceGrid");
            }
            return dRecords;
        }
        public DataTable GetNextID(string dChoice)
        {
            DataTable dRecords = new DataTable();
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "dbo.GetNextID";
                cmd.Parameters.AddWithValue("@dChoice", dChoice);
                SqlDataAdapter da = new SqlDataAdapter();
                da.SelectCommand = cmd;
                da.Fill(dRecords);
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetNextID");
            }
            return dRecords;
        }
        public DataTable GetNextGLID(string dChoice)
        {
            DataTable dRecords = new DataTable();
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "dbo.GetNextGLID";
                cmd.Parameters.AddWithValue("@dChoice", dChoice);
                SqlDataAdapter da = new SqlDataAdapter();
                da.SelectCommand = cmd;
                da.Fill(dRecords);
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetNextGLID");
            }
            return dRecords;
        }
        public string UpdateARorAP(string module, string AcctID, double amount)
        {
            string errormsg = "Done";
            string query = "";
            if (module == "AR")
            {
                query = "update Customers set acctBalance += @amount ";
                query += " where CustomerID = @dID ";
            }
            else if (module == "AP")
            {
                query = "update Suppliers set acctBalance += @amount ";
                query += " where SupplierID = @dID ";
            }
            else
            {
                errormsg = "unknown module";
                return errormsg;
            }
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cmd.Parameters.AddWithValue("@dID", AcctID);
                cmd.Parameters.AddWithValue("@amount", amount);
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errormsg = ex.Message;
                LogEvent(ex.Message, "UpdateARorAP");
            }
            return errormsg;
        }
        public DataTable FillLineItems(string InvoiceNo, int dChoice)
        {
            string query = "";
            DataTable dRecords = new DataTable();

            if (dChoice == 1)
            {
                query = "select b.InvoiceNo, b.ProductID, b.Quantity, b.Price, b.VATID," +
                     "b.Discount,0 as VATV,0 as DiscountV,b.LineTotal,b.UnitCost " +
                     "from Products a,PInvoiceLineItems b " +
                     "where b.InvoiceNo = @InvoiceNo and " +
                     "a.ProductID = b.ProductID";
            }
            else if (dChoice == 2)
            {
                query = "select b.InvoiceNo, b.ProductID,a.QuantityOnHand, b.Quantity, a.SellingPrice, b.VATID," +
                    "b.Discount,0 as VATV,0 as DiscountV,b.LineTotal,a.UnitCost,a.ProductType " +
                    "from Products a,SInvoiceLineItems b " +
                    "where b.InvoiceNo = @InvoiceNo and " +
                    "a.ProductID = b.ProductID";
            }
            else if (dChoice == 3)
            {
                query = "select b.invoiceno,b.CostCode,b.amount " +
                    "from CostItems a, InvoiceAddCosts b " +
                    "where a.CostCode = b.CostCode and " +
                    "b.invoiceno = @invoiceno";
            }
            else if (dChoice == 4)
            {
                query = "select b.InvoiceNo,b.acctCode, b.quantity, " +
                    "b.price, b.LineTotal " +
                    "from glAccounts a, NSInvoiceLineItems b " +
                    "where a.acctCode = b.acctCode and b.invoiceno = @invoiceno ";
            }
            else if (dChoice == 5)
            {
                query = "select b.InvoiceNo,b.acctCode, b.quantity, " +
                    "b.price, b.LineTotal " +
                    "from glAccounts a, NPInvoiceLineItems b " +
                    "where a.acctCode = b.acctCode and b.invoiceno = @invoiceno ";
            }
            else if (dChoice == 6)
            {
                query = "select b.xactionNo,b.ProductID, b.quantity " +
                    "from Products a, IssueLineItems b " +
                    "where a.ProductID = b.ProductID and b.xactionNo = @invoiceno ";
            }
            else if (dChoice == 7)
            {
                query = "select b.xactionNo,b.ProductID, b.quantity " +
                    "from Products a, ReceiptLineItems b " +
                    "where a.ProductID = b.ProductID and b.xactionNo = @invoiceno ";
            }
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlDataAdapter da = new SqlDataAdapter();
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cmd.Parameters.AddWithValue("@InvoiceNo", InvoiceNo);
                da.SelectCommand = cmd;
                da.Fill(dRecords);
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "FillLineItems");
            }
            return dRecords;
        }
        public string UpdateControlAccts(int PeriodNo, string[] amounts, string[] acctCodes)
        {
            string errormsg = "Control Accounts updated";
            string query = "update GLPeriodBalances set PeriodBalance += @amount ";
            query += " where acctCode = @acctCode and PeriodNo = @PeriodNo";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                for (int i = 0; i < amounts.Length; i++)
                {
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@PeriodNo", PeriodNo);
                    cmd.Parameters.AddWithValue("@amount", amounts[i]);
                    cmd.Parameters.AddWithValue("@acctCode", acctCodes[i]);
                    cmd.ExecuteNonQuery();
                }
                cn.Close();
            }
            catch (Exception ex)
            {
                errormsg = ex.Message;
            }
            return errormsg;
        }
        public DataTable GetRecords(string fieldnames, string table)
        {
            string query;
            if (fieldnames.Trim() == "")
            {
                query = "select * from " + table;
            }
            else
            {
                query = "select " + fieldnames + " from " + table;
            }
            DataTable dRecords = new DataTable();
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlDataAdapter da = new SqlDataAdapter();
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                da.SelectCommand = cmd;
                da.Fill(dRecords);
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetRecords");
            }
            return dRecords;
        }

        public DataTable GetPeriodBalances(int PeriodNo)
        {
            string query;
            query = "select " +
                "a.AcctCode,a.AcctName,a.GroupCode,b.PeriodBalance " +
                "from GLAccounts a,GLPeriodBalances b " +
                "where a.AcctCode = b.AcctCode and b.PeriodNo = @PeriodNo";
            DataTable dRecords = new DataTable();
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlDataAdapter da = new SqlDataAdapter();
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@PeriodNo", PeriodNo);
                da.SelectCommand = cmd;
                da.Fill(dRecords);
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetRecords");
            }
            return dRecords;
        }
        public ParameterClass GetRecords4ReportsFN(ParameterClass inputData)
        {
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = inputData.module;
                if (inputData.primaryFields.Count > 0)
                {
                    for (int i = 0; i < inputData.primaryFieldValues.Count; i++)
                    {
                        cmd.Parameters.AddWithValue("@" + inputData.primaryFields[i], inputData.primaryFieldValues[i]);
                    }
                }
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(inputData.DataSetRecords, inputData.table);
                inputData.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetRecords4ReportsFN");
                inputData.error = true;
                inputData.DataSetRecords = null;
                inputData.errorMessages.Add(ex.Message);
            }
            return inputData;
        }
        public ParameterClass GetRecords4ReportsTXT(ParameterClass inputData)
        {
            string query = "select * from " + inputData.table;
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(inputData.DataSetRecords, inputData.table);
                inputData.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetRecords4ReportsTXT");
                inputData.error = true;
                inputData.DataSetRecords = null;
                inputData.errorMessages.Add(ex.Message);
            }
            return inputData;
        }
        public ParameterClass GetRecords4ReportsPM(ParameterClass inputData, int qry)
        {
            string query = queryTexts[qry];
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                if (inputData.primaryFields.Count > 0)
                {
                    for (int i = 0; i < inputData.primaryFieldValues.Count; i++)
                    {
                        cmd.Parameters.AddWithValue("@" + inputData.primaryFields[i], inputData.primaryFieldValues[i]);
                    }
                }
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.Fill(inputData.DataSetRecords, inputData.table);
                inputData.error = false;
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetRecords4ReportsPM");
                inputData.error = true;
                inputData.DataSetRecords = null;
                inputData.errorMessages.Add(ex.Message);
            }
            return inputData;
        }
        public string updateInventory(string module)
        {
            string errmsg = "Inventory updated.";
            string query = "";
            if (module == "purchases")
            {
                query = "update Products set " +
                        "QuantityOnHand = QuantityOnHand + b.Quantity " +
                        "from Products a, PInvoiceLineItems b " +
                        "where a.ProductID = b.ProductID";
            }
            else
            {
                query = "update Products set " +
                        "QuantityOnHand = QuantityOnHand - b.Quantity " +
                        "from Products a, SInvoiceLineItems b " +
                        "where a.ProductID = b.ProductID " +
                        "and QuantityOnHand >= b.Quantity";
            }
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string updateSellingPrice()
        {
            string errmsg = "";
            string query;
            query = "update Products set " +
                "SellingPrice = UnitCost + (SellingMarkup/100 * UnitCost)";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();

            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string UpdateUnitCosts()
        {
            string errmsg = "Done.";
            string query = "";
            query = "update Products set " +
                "UnitCost = b.UnitCost " +
                "from Products a,vwUnitCosts b " +
                "where a.ProductID = b.ProductID";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string MarkInvoicesProcessed(string docno, string module)
        {
            string errmsg = "Done";
            string query, table, field;
            table = "SInvoiceHeader";
            field = "InvoiceNo";
            if (module == "Sales")
            {
                field = "InvoiceNo";
                table = "SInvoiceHeader";
            }
            else if (module == "Purchases")
            {
                field = "InvoiceNo";
                table = "PInvoiceHeader";
            }
            else if (module == "NSales")
            {
                table = "NSInvoiceHeader";
            }
            else if (module == "NPurchases")
            {
                table = "NPInvoiceHeader";
            }
            else if (module == "ReceiptGL")
            {
                field = "xactionID";
                table = "ReceiptGL";
            }
            else if (module == "PaymentGL")
            {
                field = "xactionID";
                table = "PaymentGL";
            }
            else if (module == "Receipts")
            {
                field = "ReceiptID";
                table = "Receipts";
            }
            else if (module == "Payments")
            {
                field = "PaymentID";
                table = "Payments";
            }
            else if (module == "GLDirect")
            {
                field = "xactionID";
                table = "GLDirect";
            }
            query = "update " + table;
            query += " set " +
                "Processed = 'y' where " + field + " = @docno and Processed = 'n'";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                cmd.Parameters.AddWithValue("@docno", docno);
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string MarkInvoicesPaid(List<string> invoices, string BankCode, DateTime BankDate, string module)
        {
            string errmsg = "Done";
            string query, table;
            table = "";
            if (module == "Sales")
            {
                table = "SInvoiceHeader";
            }
            else if (module == "Purchases")
            {
                table = "PInvoiceHeader";
            }
            query = "update " + table;
            query += " set " +
                "Paid = 'y', BankCode = @BankCode, BankDate = @BankDate " +
                "where InvoiceNo = @InvoiceNo and Processed = 'y'";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                for (int i = 0; i < invoices.Count; i++)
                {
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@BankCode", BankCode);
                    cmd.Parameters.AddWithValue("@BankDate", BankDate);
                    cmd.Parameters.AddWithValue("@InvoiceNo", invoices[i]);
                    cmd.ExecuteNonQuery();
                }
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string UpdateGLPeriodBalance(int PeriodNo, double Amount, string AcctCode)
        {
            string errmsg = "Done";
            string query;
            query = "update GLPeriodBalances set " +
                "PeriodBalance += @Amount " +
                "where AcctCode = @AcctCode and PeriodNo = @PeriodNo";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@PeriodNo", PeriodNo);
                cmd.Parameters.AddWithValue("@Amount", Amount);
                cmd.Parameters.AddWithValue("@AcctCode", AcctCode);
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string GLAccountsToGLPeriodBalances(int PeriodNo)
        {
            string query;
            string errmsg = "Done";
            query = "update GLPeriodBalances set " +
                "PeriodBalance = b.AcctBalance " +
                "from GLPeriodBalances a, GLAccounts b " +
                "where a.AcctCode = b.AcctCode and a.PeriodNo = @PeriodNo";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@PeriodNo", PeriodNo);
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string GLPeriodBalancesToGLAccount(int PeriodNo)
        {
            string query;
            string errmsg = "Done";
            query = "update GLAccounts set " +
                "AcctBalance = b.PeriodBalance " +
                "from GLAccounts a,GLPeriodBalances b " +
                "where a.AcctCode = b.AcctCode and b.PeriodNo = @PeriodNo";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@PeriodNo", PeriodNo);
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string GetNetProfit(int PeriodNo)
        {
            string errmsg = "Done";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "dbo.GetNetProfit";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@PeriodNo", PeriodNo);
                cn.Open();
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string CopyBalancesUpTo(int PeriodNo)
        {
            string queryOut, queryIn;
            string errmsg = "Done";
            queryIn = "update GLAccounts set " +
                "AcctBalance = b.PeriodBalance " +
                "from GLAccounts a,GLPeriodBalances b " +
                "where a.AcctCode = b.AcctCode and b.PeriodNo = @PeriodNo";
            queryOut = "update GLPeriodBalances set " +
                "PeriodBalance = b.AcctBalance " +
                "from GLPeriodBalances a, GLAccounts b " +
                "where a.AcctCode = b.AcctCode and a.PeriodNo = @PeriodNo";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cn.Open();
                for (int i = 1; i < PeriodNo; i++)
                {
                    cmd.CommandText = queryIn;
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@PeriodNo", i);
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = queryOut;
                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@PeriodNo", i + 1);
                    cmd.ExecuteNonQuery();
                }
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string PeriodToPeriod(int FirstPeriod, int SecondPeriod)
        {
            string queryOut, queryIn;
            string errmsg = "Done";
            queryIn = "update GLAccounts set " +
                "AcctBalance = b.PeriodBalance " +
                "from GLAccounts a,GLPeriodBalances b " +
                "where a.AcctCode = b.AcctCode and b.PeriodNo = @PeriodNo";
            queryOut = "update GLPeriodBalances set " +
                "PeriodBalance = b.AcctBalance " +
                "from GLPeriodBalances a, GLAccounts b " +
                "where a.AcctCode = b.AcctCode and a.PeriodNo = @PeriodNo";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cn.Open();
                cmd.CommandText = queryIn;
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@PeriodNo", FirstPeriod);
                cmd.ExecuteNonQuery();
                cmd.CommandText = queryOut;
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@PeriodNo", SecondPeriod);
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public string SaveX(string xactionID, string acctID, string xactionCode,
            DateTime xactionDate, double xactionAmount, string xactionRef, string table)
        {
            string errmsg = "Done";
            string query;
            query = "insert into " + table + " values (";
            query += "@xactionID,@acctID,@xactionCode,@xactionDate,@xactionAmount,@xactionRef)";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                cn.Open();
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@xactionID", xactionID);
                cmd.Parameters.AddWithValue("@acctID", acctID);
                cmd.Parameters.AddWithValue("@xactionCode", xactionCode);
                cmd.Parameters.AddWithValue("@xactionDate", xactionDate);
                cmd.Parameters.AddWithValue("@xactionAmount", xactionAmount);
                cmd.Parameters.AddWithValue("@xactionRef", xactionRef);
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }
        public DataTable GetXRecords(DateTime dFrom, DateTime dTo, string table, string acctID)
        {
            DataTable dRecords = new DataTable();
            string query = "";
            string fields = "xactionDescription,xactionDate,amount,DebitCredit,";
            fields += "0 as dDebit, 0 as dCredit, 0 as dBalance,xactionRef";
            query = "select " + fields + " from " + table;
            query += " where xactionDate between @dFrom and @dTo and dAcctID = @acctID";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlDataAdapter da = new SqlDataAdapter();
                SqlCommand cmd = cn.CreateCommand();
                cmd.CommandText = query;
                da.SelectCommand = cmd;
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@acctID", acctID);
                cmd.Parameters.AddWithValue("@dFrom", dFrom);
                cmd.Parameters.AddWithValue("@dTo", dTo);
                da.Fill(dRecords);
            }
            catch (Exception ex)
            {
                LogEvent(ex.Message, "GetXRecords");
                dRecords = null;
            }
            return dRecords;
        }
        public string GetData4IncomeStatement()
        {
            string query, errmsg;
            errmsg = "Done";
            query = "insert into vwIncomeStatement4RPT " +
                "select AcctCode,AcctName,GroupCode,AcctBalance from vwIncomeStatement";
            try
            {
                SqlConnection cn = new SqlConnection(cnString);
                SqlDataAdapter da = new SqlDataAdapter();
                SqlCommand cmd = cn.CreateCommand();
                cn.Open();
                cmd.CommandText = "delete from IncomeStatement";
                cmd.ExecuteNonQuery();
                cmd.CommandText = query;
                cmd.ExecuteNonQuery();
                query = "insert into IncomeStatement " +
                     "select '7200000010','Gross Profit','52',0,10";
                cmd.CommandText = query;
                cmd.ExecuteNonQuery();
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandText = "dbo.GetData4IncomeStatement";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "dbo.updateRanks";
                cmd.ExecuteNonQuery();
                cn.Close();
            }
            catch (Exception ex)
            {
                errmsg = ex.Message;
            }
            return errmsg;
        }

    }
}
