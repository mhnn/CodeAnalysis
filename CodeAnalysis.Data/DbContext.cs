using Spectre.Console;
using SqlKata.Execution;
using System.Data.SqlClient;
using CodeAnalysis.Model;
using CodeAnalysis.Until;

namespace CodeAnalysis.Data
{
    /// <summary>
    /// 数据库操作
    /// </summary>
    public class DbContext(QueryFactory db)
    {
        /// <summary>
        /// MethodDictionary表中的字段
        /// </summary>
        private readonly string[] MethodDictionaryColumns = MethodDictionaryInfo.GetFieldNames();
        /// <summary>
        /// MethodDictionary表名
        /// </summary>
        private readonly string MethodDictionaryTableName = MethodDictionaryInfo.GetTableName();
        /// <summary>
        /// MethodRelation表中的字段
        /// </summary>
        private readonly string[] MethodRelationColumns = MethodRelationInfo.GetFieldNames();
        /// <summary>
        /// MethodRelation表名
        /// </summary>
        private readonly string MethodRelationTableName = MethodRelationInfo.GetTableName();
        /// <summary>
        /// 删除旧记录
        /// </summary>
        /// <returns></returns>
        public async Task DeleteOldRecords()
        {
            var deleteRows = await db.Query(MethodDictionaryTableName).DeleteAsync();
            AnsiConsole.Markup($"\n删除[green]MethodDictionary[/]表旧数据完成，共[green]{deleteRows}[/]行！");
            deleteRows = await db.Query(MethodRelationTableName).DeleteAsync();
            AnsiConsole.Markup($"\n删除[green]MethodRelation[/]表旧数据完成，共[green]{deleteRows}[/]行！");
        }
        /// <summary>
        /// 新增记录
        /// </summary>
        /// <param name="methodCalls">方法调用关系集合</param>
        /// <returns></returns>
        public async Task InsertNewRecords(List<MethodRelationView> methodCalls)
        {
            var batchMethodDictionaries = methodCalls
                .Select<MethodRelationView, List<MethodDictionaryInfo>>(m => [m.Callee, m.Caller])
                .SelectMany(m => m.ToList())
                .Distinct().ToList();
            #region 处理项目中以面向接口调用时，被调用方的namespace都是interface，应当明确为对应实现
            //List<MethodRelationView> needDeleteRelations = [];
            //List<MethodRelationView> needAddRelations = [];
            //var interfaces = methodCalls.Where(item => item.Callee.NameSpace.EndsWith("Interface")).ToArray();
            //for (int i = interfaces.Length - 1; i >= 0 ; i--)
            //{
            //    var item = interfaces[i];
            //    var callee = item.Callee;
            //    List<MethodDictionaryInfo> second = [callee];
            //    // 从batchMethodDictionarys中找对应实现
            //    var implements = batchMethodDictionarys
            //        .AsParallel()
            //        .Except(second.AsParallel())
            //        .Where(m => m.ClassName == callee.ClassName && m.MethodName == callee.MethodName && m.Parameters == callee.Parameters && m.ReturnType == callee.ReturnType)
            //        .ToList();
            //    if (implements.Count == 0)
            //    {
            //        continue;
            //    }
            //    // 原关系删除，增添新关系
            //    methodCalls.Remove(item);
            //    // 由于一个接口可能存在多实现，所以可能会添加多条关系
            //    implements.ForEach(implement =>
            //    {
            //        methodCalls.Add(new MethodRelationView
            //        {
            //            Caller = item.Caller,
            //            Callee = implement
            //        });
            //    });
            //}
            #endregion
            // 设置字典数据主键
            var id = 1;
            batchMethodDictionaries.ForEach(m => m.MethodDictionaryID = id++);

            // 方法关系数据
            var insertMethodRelationInfos = methodCalls
                .AsParallel()
                .Where(m => m.Caller != null && m.Callee != null)
                .Select(m =>new MethodRelationInfo
                {
                    CallerID = batchMethodDictionaries.Find(n => n.Equals(m.Caller))!.MethodDictionaryID,
                    CalleeID =  batchMethodDictionaries.Find(n => n.Equals(m.Callee))!.MethodDictionaryID,
                })
                .Distinct().ToArray();
            // 插入数据
            await InsertRecordRow(MethodDictionaryTableName, MethodDictionaryColumns, batchMethodDictionaries.ToArray());
            await InsertRecordRow(MethodRelationTableName, MethodRelationColumns, insertMethodRelationInfos);
        }

        /// <summary>
        /// 分批插入数据
        /// </summary>
        /// <typeparam name="T">BaseModelInfo的子类</typeparam>
        /// <param name="tableName">插入的数据表</param>
        /// <param name="columns">插入的数据列</param>
        /// <param name="valuesCollection">数据集合</param>
        /// <param name="chunk">设置合理的数据插入行数|每个批次处理不超过 2100 个参数</param>
        /// <returns></returns>
        private async Task InsertRecordRow<T>(string tableName, string[] columns, T[] valuesCollection,int chunk = 200) where T : BaseModelInfo
        {
            var chunks = valuesCollection.Select(m => m.GetValueArray()).Chunk(chunk).ToArray();
            Console.WriteLine($"\n插入数据已分为{chunks.Length}批，开始插入...\n");
            var addRows = 0;
            for (int i = 0; i < chunks.Length; i++)
            {
                Utility.DisplayProgress(i, chunks.Length, "插入数据库批数");
                if (chunks[i] == null)
                {
                    continue;
                }
                try
                {
                    addRows += await db.Query(tableName).InsertAsync(columns!, chunks[i]);
                }
                catch (SqlException sqlEx )
                {
                    AnsiConsole.WriteLine($"\n插入数据异常，ex=[red]【{sqlEx.Message}】[/]\n");
                    Console.WriteLine($"\n分析截断字符串..\n");
                    int start = chunk * i;
                    int end = start + chunk <= valuesCollection.Length ? start + chunk : valuesCollection.Length;
                    var metaDataAnalyzer = new SQLKataMetadataAnalyzer(db);
                    await metaDataAnalyzer.AnalyzeTableForTruncation(tableName, valuesCollection.Take(new Range(start, end)).Select(m => m.ToFieldDictionary()));
                }
                catch (Exception ex)
                {
                    AnsiConsole.MarkupLine($"[red]插入数据异常[/]\n");
                    Utility.DisplayException(ex);
                }
            }
            AnsiConsole.MarkupLine($"\n\n插入新数据完成，共[blue]{addRows}[/]行");
        }
    }
}
