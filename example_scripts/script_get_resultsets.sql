-- drop temp table if present (same batch)
IF OBJECT_ID('tempdb..#TempTable') IS NOT NULL
    DROP TABLE #TempTable;

DECLARE @sql NVARCHAR(MAX);
DECLARE @resultsets NVARCHAR(MAX);
DECLARE @execWrapper NVARCHAR(MAX);

-- create temp table in this session so metadata is available
SELECT TOP (1)
      [id]
    , [event]
    , [computer]
    , [operator]
    , [source]
    , [sourceid]
    , [executionid]
    , [starttime]
    , [endtime]
    , [datacode]
    , [databytes]
    , [message]
INTO #TempTable
FROM dbo.sysssislog;

-- the SELECT text to execute
SET @sql = N'SELECT
      [id]
    , [event]
    , [computer]
    , [operator]
    , [source]
    , [sourceid]
    , [executionid]
    , [starttime]
    , [endtime]
    , [datacode]
    , [databytes]
    , [message]
FROM dbo.sysssislog;';

-- build WITH RESULT SETS spec from temp table metadata
SELECT @resultsets = N'(( ' +
    STRING_AGG(
        N'    ' + QUOTENAME(c.name) + N' ' +
        CASE 
            WHEN t.name IN (N'varchar',N'char',N'varbinary',N'binary')
                THEN t.name + N'(' +
                     CASE WHEN c.max_length = -1 THEN N'MAX'
                          ELSE CAST(c.max_length AS NVARCHAR(10)) END + N')'
            WHEN t.name IN (N'nvarchar',N'nchar')
                THEN t.name + N'(' +
                     CASE WHEN c.max_length = -1 THEN N'MAX'
                          ELSE CAST(c.max_length / 2 AS NVARCHAR(10)) END + N')'
            WHEN t.name IN (N'decimal',N'numeric')
                THEN t.name + N'(' +
                     CAST(c.precision AS NVARCHAR(10)) + N',' +
                     CAST(c.scale AS NVARCHAR(10)) + N')'
            ELSE t.name
        END +
        CASE WHEN c.is_nullable = 1 THEN N' NULL' ELSE N' NOT NULL' END
    , N',' + CHAR(13) + CHAR(10)) WITHIN GROUP (ORDER BY c.column_id)
    + CHAR(13) + CHAR(10) + N'))'
FROM tempdb.sys.columns c
JOIN tempdb.sys.types t
    ON c.user_type_id = t.user_type_id
WHERE c.object_id = OBJECT_ID('tempdb..#TempTable');

-- guard against NULL resultsets
IF @resultsets IS NULL
BEGIN
    RAISERROR('Could not build result-set definition. Ensure #TempTable exists and has columns.', 16, 1);
    RETURN;
END

-- build exec wrapper using EXEC()
SET @execWrapper = N'EXEC(''' + REPLACE(@sql, N'''', N'''''''') + N''') WITH RESULT SETS ' + @resultsets + N';';

-- inspect before running
PRINT @execWrapper;

-- execute in TRY/CATCH (uncomment to run)
 BEGIN TRY
     EXEC(@execWrapper);
 END TRY
  BEGIN CATCH
      SELECT ERROR_NUMBER() AS ErrorNumber, ERROR_MESSAGE() AS ErrorMessage;
  END CATCH;