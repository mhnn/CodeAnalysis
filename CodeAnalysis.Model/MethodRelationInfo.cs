using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;

namespace CodeAnalysis.Model
{
    [Table("MethodRelation")]
    public class MethodRelationInfo: BaseModelInfo
    {
        /// <summary>
        /// 调用者ID
        /// </summary>
        public int CallerID {  get; set; }
        /// <summary>
        /// 被调用者ID
        /// </summary>
        public int CalleeID { get; set; }

        /// <summary>
        /// 获取当前类的所有字段名
        /// </summary>
        /// <returns></returns>
        public static string[] GetFieldNames()
        {
            // 获取所有字段
            var fields = typeof(MethodRelationInfo).GetProperties();
            return fields.Select(m => m.Name).ToArray();
        }

        /// <summary>
        /// 获取表名
        /// </summary>
        /// <returns>当前类映射的数据库表名</returns>
        /// <exception cref="Exception"></exception>
        public static string GetTableName()
        {
            var tableAttribute = typeof(MethodRelationInfo).GetCustomAttribute<TableAttribute>();
            if (tableAttribute == null)
            {
                throw new Exception($"{typeof(MethodRelationInfo).AssemblyQualifiedName}未配置TableAttribute");
            }
            return tableAttribute.Name;
        }

        public override bool Equals(object? obj)
        {
            return obj is MethodRelationInfo info &&
                   CallerID == info.CallerID &&
                   CalleeID == info.CalleeID;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(CallerID, CalleeID);
        }
    }
}
