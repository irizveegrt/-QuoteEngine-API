#region Using
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Text;
#endregion

namespace Domain.SARepositories.Extensions
{
    /// <summary>
    /// This class provides extension methods for the IDataReader interface.
    /// </summary>
    public static class IDataReaderExtensions
    {
        /// <summary>
        /// Gets a boolean value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a boolean value from the IDataReader instance.</returns>
        static public bool GetBoolean(this IDataReader dr, string name)
        {
            bool v = default(bool); try { v = dr.GetBoolean(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a char value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a char value from the IDataReader instance.</returns>
        static public char GetChar(this IDataReader dr, string name)
        {
            char v = default(char); try { v = dr.GetChar(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a byte value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a byte value from the IDataReader instance.</returns>
        static public int GetByte(this IDataReader dr, string name)
        {
            byte v = default(byte); try { v = dr.GetByte(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a 16-bit integer value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a 16-bit integer value from the IDataReader instance.</returns>
        static public int GetInt16(this IDataReader dr, string name)
        {
            int v = default(int); try { v = dr.GetInt16(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a 32-bit integer value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a 32-bit integer value from the IDataReader instance.</returns>
        static public int GetInt32(this IDataReader dr, string name)
        {
            int v = default(int); try { v = dr.GetInt32(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a 64-bit integer value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a 64-bit integer value from the IDataReader instance.</returns>
        static public long GetInt64(this IDataReader dr, string name)
        {
            long v = default(long); try { v = dr.GetInt64(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a string value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a string value from the IDataReader instance.</returns>
        static public string GetStringEx(this IDataReader dr, string name)
        {
            string v = default(string); try { v = dr.GetString(dr.GetOrdinal(name)); } catch { }
            return v == null ? string.Empty : v;
        }

        /// <summary>
        /// Gets a DateTime value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a DateTime value from the IDataReader instance.</returns>
        static public DateTime GetDateTime(this IDataReader dr, string name)
        {
            DateTime v = default(DateTime); try { v = dr.GetDateTime(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a decimal value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a decimal value from the IDataReader instance.</returns>
        static public decimal GetDecimal(this IDataReader dr, string name)
        {
            decimal v = default(decimal); try { v = dr.GetDecimal(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a nullable decimal value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a nullable decimal value from the IDataReader instance.</returns>
        static public decimal? GetNullableDecimal(this IDataReader dr, string name)
        {
            return dr.IsDBNull(dr.GetOrdinal(name)) ? (decimal?)null :
                   dr.GetDecimal(dr.GetOrdinal(name));
        }

        /// <summary>
        /// Gets a double value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a double value from the IDataReader instance.</returns>
        static public double GetDouble(this IDataReader dr, string name)
        {
            double v = default(double); try { v = dr.GetDouble(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets a float value from the IDataReader instance.
        /// </summary>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns a float value from the IDataReader instance.</returns>
        static public float GetFloat(this IDataReader dr, string name)
        {
            float v = default(float); try { v = dr.GetFloat(dr.GetOrdinal(name)); } catch { }
            return v;
        }

        /// <summary>
        /// Gets an enum value from the IDataReader instance.
        /// </summary>
        /// <typeparam name="TEnum">The type of the enum.</typeparam>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns an enum value from the IDataReader instance.</returns>
        static public TEnum GetEnum<TEnum>(this IDataReader dr, string name) where TEnum : struct
        {
            TEnum v; Enum.TryParse<TEnum>(dr.GetInt32(name).ToString(), out v); return v;
        }

        /// <summary>
        /// Gets an enum value from the IDataReader instance by name.
        /// </summary>
        /// <typeparam name="TEnum">The type of the enum.</typeparam>
        /// <param name="dr">The IDataReader instance.</param>
        /// <param name="name">The name of the column.</param>
        /// <returns>Returns an enum value from the IDataReader instance by name.</returns>
        static public TEnum GetEnumName<TEnum>(this IDataReader dr, string name) where TEnum : struct
        {
            TEnum v; Enum.TryParse<TEnum>(dr.GetStringEx(name), out v); return v;
        }

        /// <summary>
        /// Writes the data from the IDataReader instance to a CSV file.
        /// </summary>
        /// <param name="dataReader">The IDataReader instance.</param>
        /// <param name="fileName">The name of the CSV file.</param>
        /// <param name="includeHeaderAsFirstRow">A boolean value indicating whether to include the header as the first row.</param>
        public static void ToCsv(this IDataReader dataReader, string fileName, bool includeHeaderAsFirstRow)
        {
            try
            {
                #region How_to_use_this_CALLER_COPYTHISCODE_to_write_data_received_from_database_to_File
                //if (2 == mockupSuppressWarning + 1)
                //{
                //    var csvfileName = Path.Combine(@"C:\Granite.app.logs\", DateTime.Now.ToString("CostCatalog_" +"yyyy-dd-M--HH-mm-ss") + ".csv");
                //    //for debugging, write all data received from database to a csv file 
                //    using (SqlDataReader sqlDataReaderForLogging = await cmd.ExecuteReaderAsync())
                //    {
                //        sqlDataReaderForLogging.ToCsv(csvfileName, true);

                //    }
                //}
                #endregion How_to_use_this_CALLER_COPYTHISCODE_to_write_data_received_from_database_to_File

                const string Separator = ",";

                StreamWriter streamWriter = new StreamWriter(fileName);

                StringBuilder sb = null;

                if (includeHeaderAsFirstRow)
                {
                    sb = new StringBuilder();
                    for (int index = 0; index < dataReader.FieldCount; index++)
                    {
                        if (dataReader.GetName(index) != null)
                            sb.Append(dataReader.GetName(index));

                        if (index < dataReader.FieldCount - 1)
                            sb.Append(Separator);
                    }
                    streamWriter.WriteLine(sb.ToString());
                }

                while (dataReader.Read())
                {
                    sb = new StringBuilder();
                    for (int index = 0; index < dataReader.FieldCount; index++)
                    {
                        if (!dataReader.IsDBNull(index))
                        {
                            string value = dataReader.GetValue(index).ToString();
                            if (dataReader.GetFieldType(index) == typeof(String))
                            {
                                if (value.IndexOf("\"") >= 0)
                                    value = value.Replace("\"", "\"\"");

                                if (value.IndexOf(Separator) >= 0)
                                    value = "\"" + value + "\"";
                            }
                            sb.Append(value);
                        }

                        if (index < dataReader.FieldCount - 1)
                            sb.Append(Separator);
                    }

                    if (!dataReader.IsDBNull(dataReader.FieldCount - 1))
                        sb.Append(dataReader.GetValue(dataReader.FieldCount - 1).ToString().Replace(Separator, " "));

                    streamWriter.WriteLine(sb.ToString());
                }
                dataReader.Close();
                streamWriter.Close();
            }
            catch (Exception rex)
            {
                string ex = rex.Message;
            }
        }
    }
}