namespace CodeAnalysis.Model
{
    public class MethodRelationView
    {
        /// <summary>
        /// 调用者
        /// </summary>
        public MethodDictionaryInfo? Caller { get; set; }
        /// <summary>
        /// 被调用者
        /// </summary>
        public MethodDictionaryInfo? Callee { get; set; }

        /// <summary>
        /// 判断调用者与被调用者是否相同
        /// </summary>
        /// <returns></returns>
        public bool AreCallerAndCalleeEqual()
        {
            if (Caller != null && Callee != null)
            { 
                return Caller.Equals(Callee);
            }
            return false;
        }
    }
}
