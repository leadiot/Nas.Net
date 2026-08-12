namespace Com.Scm.Nas
{
    public class NasSyncResult
    {
        public NasSyncResultEnum Result { get; set; }

        public object Data { get; set; }

        public static NasSyncResult Accepted(object data)
        {
            return new NasSyncResult
            {
                Result = NasSyncResultEnum.Accepted,
                Data = data
            };
        }

        public static NasSyncResult Rejected(object data)
        {
            return new NasSyncResult
            {
                Result = NasSyncResultEnum.Rejected,
                Data = data
            };
        }

        public static NasSyncResult NotFound()
        {
            return new NasSyncResult
            {
                Result = NasSyncResultEnum.NotFound
            };
        }
    }

    public enum NasSyncResultEnum
    {
        None,
        Accepted,
        Rejected,
        NotFound
    }
}
