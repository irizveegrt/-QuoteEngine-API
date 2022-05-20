#region Using
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
#endregion

namespace QuoteEngineMonitor.Repository.Extensions
{
    public static class DataTableExtensions
    {
        public static void SetColumnsOrder(this DataTable dataTable, params string[] columnNames)
        {
            int columnIndex = 0;
            foreach (var columnName in columnNames)
            {
                dataTable.Columns[columnName].SetOrdinal(columnIndex);
                columnIndex++;
            }
        }

        public static DataTable ConvertTo<T>(this IList<T> list, IDictionary<string, string> propertyToColumnName, Func<string, object, object> convert = null)
        {
            DataTable dataTable = CreateTable<T>(propertyToColumnName);
            PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(typeof(T));

            foreach (T item in list)
            {
                DataRow row = dataTable.NewRow(); dataTable.Rows.Add(row);

                foreach (PropertyDescriptor prop in properties)
                {
                    string pn = prop.Name;
                    if (propertyToColumnName.ContainsKey(pn))
                    {
                        pn = propertyToColumnName[pn];
                        object val = prop.GetValue(item); row[pn] = convert == null ? val : convert(prop.Name, val);
                    }
                }
            }

            return dataTable;
        }

        public static DataTable CreateTable<T>(IDictionary<string, string> propertyToColumnName = null)
        {
            Type entityType = typeof(T); DataTable dataTable = new DataTable(entityType.Name);
            PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(entityType);

            foreach (PropertyDescriptor prop in properties)
            {
                string pn = prop.Name;
                if (propertyToColumnName.ContainsKey(pn))
                {
                    pn = propertyToColumnName[pn]; dataTable.Columns.Add(pn, prop.PropertyType == typeof(DateTime)? typeof(string): prop.PropertyType);
                }
            }

            return dataTable;
        }
    }
}
