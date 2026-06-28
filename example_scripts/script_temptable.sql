SELECT TOP (1) [id]
      ,[event]
      ,[computer]
      ,[operator]
      ,[source]
      ,[sourceid]
      ,[executionid]
      ,[starttime]
      ,[endtime]
      ,[datacode]
      ,[databytes]
      ,[message] into #temptable
  FROM [dbo].[sysssislog] ;

SELECT
    'CREATE TABLE #TempTable (' + CHAR(13) + CHAR(10) +
    STRING_AGG(
        '    [' + c.name + '] ' +
        CASE 
            WHEN t.name IN ('varchar','char','varbinary','binary')
                THEN t.name + '(' + 
                     CASE WHEN c.max_length = -1 THEN 'MAX' 
                          ELSE CAST(c.max_length AS VARCHAR(10)) END + ')'
            WHEN t.name IN ('nvarchar','nchar')
                THEN t.name + '(' + 
                     CASE WHEN c.max_length = -1 THEN 'MAX' 
                          ELSE CAST(c.max_length / 2 AS VARCHAR(10)) END + ')'
            WHEN t.name IN ('decimal','numeric')
                THEN t.name + '(' + 
                     CAST(c.precision AS VARCHAR(10)) + ',' + 
                     CAST(c.scale AS VARCHAR(10)) + ')'
            ELSE t.name
        END +
        CASE WHEN c.is_nullable = 1 THEN ' NULL' ELSE ' NOT NULL' END
    , ',' + CHAR(13) + CHAR(10)) +
    CHAR(13) + CHAR(10) + ');' AS CreateTableScript
FROM tempdb.sys.columns c
JOIN tempdb.sys.types t 
    ON c.user_type_id = t.user_type_id
WHERE c.object_id = OBJECT_ID('tempdb..#TempTable');
