using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sample
{
    public class ParameterClass
    {
        public bool found, error, deleteFirst, getNextID;
        public int rowCount, columnCount, nextID;
        public List<string> errorMessages;
        public List<string> tables, fields, fieldValues, primaryFields, primaryFieldValues;
        public string table, sourceTable, destinationTable, sourceFields, destinationFields;
        public DataTable DataTableRecords;
        public DataSet DataSetRecords;
        public string module, orderBy;
        public ParameterClass()
        {
            found = false;
            error = false;
            rowCount = 0;
            columnCount = 0;
            nextID = 0;
            errorMessages = new List<string>();
            fields = new List<string>();
            fieldValues = new List<string>();
            primaryFields = new List<string>();
            primaryFieldValues = new List<string>();
            DataTableRecords = new DataTable();
            DataSetRecords = new DataSet();
        }
    }
}
