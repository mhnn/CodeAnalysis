using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;

namespace CodeAnalysis.Model
{
    /// <summary>
    /// 表示方法之间的关系信息。
    /// </summary>
    [Table("MethodDictionary")]
    public class MethodDictionaryInfo: BaseModelInfo
    {
        /// <summary>
        /// 主键ID
        /// </summary>
        [Key]
        public int MethodDictionaryID { get; set; }
        /// <summary>
        /// 获取或设置命名空间名称。
        /// </summary>
        public string? NameSpace { get; set; }

        /// <summary>
        /// 获取或设置类名。
        /// </summary>
        public string? ClassName { get; set; }

        /// <summary>
        /// 获取或设置方法名。
        /// </summary>
        public string? MethodName { get; set; }

        /// <summary>
        /// 获取或设置方法参数列表。
        /// </summary>
        public string? Parameters { get; set; }

        /// <summary>
        /// 获取或设置方法返回类型。
        /// </summary>
        public string? ReturnType { get; set; }




        /// <summary>
        /// 获取当前类的所有字段名
        /// </summary>
        /// <returns></returns>
        public static string[] GetFieldNames()
        {
            // 获取所有字段
            var fields = typeof(MethodDictionaryInfo).GetProperties();
            return fields.Select(m => m.Name).ToArray();
        }

        /// <summary>
        /// 获取表名
        /// </summary>
        /// <returns>当前类映射的数据库表名</returns>
        /// <exception cref="Exception"></exception>
        public static string GetTableName()
        {
            var tableAttribute = typeof(MethodDictionaryInfo).GetCustomAttribute<TableAttribute>();
            if (tableAttribute == null)
            {
                throw new Exception($"{typeof(MethodDictionaryInfo).AssemblyQualifiedName}未配置TableAttribute");
            }
            return tableAttribute.Name;
        }

        public override bool Equals(object? obj)
        {
            return obj is MethodDictionaryInfo info &&
                   NameSpace == info.NameSpace &&
                   ClassName == info.ClassName &&
                   MethodName == info.MethodName &&
                   Parameters == info.Parameters &&
                   ReturnType == info.ReturnType;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(NameSpace, ClassName, MethodName, Parameters, ReturnType);
        }

    }

}
