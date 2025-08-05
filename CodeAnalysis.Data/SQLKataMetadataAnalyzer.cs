using Spectre.Console;
using SqlKata.Execution;

namespace CodeAnalysis.Data
{
    public class ColumnInfo
    {
        /// <summary>
        /// 数据库子字段列名
        /// </summary>
        public required string ColumnName { get; set; }
        /// <summary>
        /// 数据库字段数据类型
        /// </summary>
        public required string DataType { get; set; }
        /// <summary>
        /// 字段长度
        /// </summary>
        public int? MaxLength { get; set; }
    }
    /// <summary>
    /// 数据库保存截断字符串，进行元数据分析，判断出截断的字段
    /// </summary>
    public class SQLKataMetadataAnalyzer
    {
        /// <summary>
        /// SQLKata查询工厂
        /// </summary>
        private readonly QueryFactory _db;
        /// <summary>
        /// 检查的数据类型 | 检查字符串
        /// </summary>
        private List<string> checkDataType = ["varchar", "nvarhar"];
        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="db"></param>
        public SQLKataMetadataAnalyzer(QueryFactory db)
        {
            _db = db;
        }
        /// <summary>
        /// 分析本地事务中的数据 | 发生截断字符串的字段
        /// </summary>
        /// <param name="tableName">分析的数据库表</param>
        /// <param name="datas">插入数据库的表数据</param>
        /// <returns></returns>
        public async Task AnalyzeTableForTruncation(string tableName, IEnumerable<Dictionary<string,string>> datas)
        {
            // 获取表的元数据
            var columnInfos = await GetTableMetadata(tableName);
            //判断截断字符串
            foreach (var dataRow in datas)
            {
                foreach (var column in columnInfos)
                {
                    if (checkDataType.Contains(column.DataType) && column.MaxLength.HasValue)
                    {
                        if(!dataRow.ContainsKey(column.ColumnName) ||dataRow[column.ColumnName] ==null)
                        {
                            continue;
                        }
                        var value = dataRow[column.ColumnName].ToString();
                        if (value != null && value!.ToCharArray().Length > column.MaxLength.Value/2)
                        {
                            AnsiConsole.Markup($"截断字符串发生在：Table=【[red]{tableName}.{column.ColumnName}[/]】: 内容：{value}");
                            AnsiConsole.Markup($"异常字段长度：[green]{value!.Length }[/]; 要求最大字段长度：[blue]{ column.MaxLength.Value}[/]");
                        }
                    }
                }
            }
        }
        /// <summary>
        /// 获取表结构 元数据信息
        /// </summary>
        /// <param name="tableName">查询的表名</param>
        /// <returns>ColumnInfo</returns>
        private async Task<List<ColumnInfo>> GetTableMetadata(string tableName)
        {
            var query = $"SELECT COLUMN_NAME, DATA_TYPE,CHARACTER_MAXIMUM_LENGTH FROM  INFORMATION_SCHEMA.COLUMNS WHERE  TABLE_NAME = '{tableName}'";

            IEnumerable<dynamic>? result = await _db.SelectAsync<dynamic>(query, new { tableName });
            return result.Select(m=>new ColumnInfo
            {
                ColumnName = m.COLUMN_NAME,
                DataType = m.DATA_TYPE,
                MaxLength = m.CHARACTER_MAXIMUM_LENGTH
            }).ToList();
        }
    }
}
