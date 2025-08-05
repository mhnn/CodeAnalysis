using System.Dynamic;
using System.Reflection;

namespace CodeAnalysis.Model
{
    public abstract class BaseModelInfo
    {
        /// <summary>
        /// 获取值组成的数组
        /// </summary>
        /// <returns></returns>
        public object[] GetValueArray()
        {
            PropertyInfo[] properties = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            object[] values = new object[properties.Length];
            for (int i = 0; i < properties.Length; i++)
            {
                values[i] = properties[i].GetValue(this);
            }
            return values;
        }
        /// <summary>
        /// 获取string类型的Dictionary<字段名，字段值>
        /// </summary>
        /// <returns></returns>
        public Dictionary<string, string> ToFieldDictionary()
        {
            PropertyInfo[] properties = GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
            object[] values = new object[properties.Length];
            var dictionary = new Dictionary<string,string>();
            for (int i = 0; i < properties.Length; i++)
            {
                if (properties[i].PropertyType.Name == "String" && properties[i] != null)
                {
                    var a = properties[i].GetValue(this);
                    dictionary.TryAdd(properties[i].Name, properties[i].GetValue(this).ToString());
                }
            }
            return dictionary;
        }
    }
}
