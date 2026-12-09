namespace AdoptAPet.Services.Core.Helpers
{
    using Microsoft.Data.SqlClient;
    using Microsoft.EntityFrameworkCore;

    using System.Data.Common;
    using System.Reflection;

    public static class DatabaseConstraintHelper
    {
        public static bool IsUniqueConstraintViolation(
            DbUpdateException exception)
        {
            if (exception.InnerException is SqlException sqlException)
            {
                return sqlException.Number is 2601 or 2627;
            }

            if (exception.InnerException is DbException dbException &&
                dbException.GetType().FullName ==
                    "Microsoft.Data.Sqlite.SqliteException")
            {
                PropertyInfo? property = dbException.GetType()
                    .GetProperty("SqliteExtendedErrorCode");

                if (property?.GetValue(dbException) is int extendedCode)
                {
                    return extendedCode == 2067;
                }
            }

            return false;
        }
    }
}