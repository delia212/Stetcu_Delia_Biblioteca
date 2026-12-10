using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Biblioteca.Data;

public class QueryCounterInterceptor : DbCommandInterceptor
{
	public int QueryCount { get; private set; }

	public void Reset()
	{
		QueryCount = 0;
	}

	public override InterceptionResult<DbDataReader> ReaderExecuting(
		DbCommand command,
		CommandEventData eventData,
		InterceptionResult<DbDataReader> result)
	{
		QueryCount++;

		return base.ReaderExecuting(
			command, eventData, result);
	}

	public override ValueTask<InterceptionResult<DbDataReader>>
		ReaderExecutingAsync(
			DbCommand command,
			CommandEventData eventData,
			InterceptionResult<DbDataReader> result,
			CancellationToken cancellationToken = default)
	{
		QueryCount++;

		return base.ReaderExecutingAsync(
			command, eventData, result, cancellationToken);
	}
}
