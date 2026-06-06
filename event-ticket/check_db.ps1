$connString = 'Data Source=localhost;Initial Catalog=EventsTicket;Integrated Security=True'
$conn = New-Object System.Data.SqlClient.SqlConnection($connString)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = 'SELECT Id, Code, StartDate, EndDate FROM Coupons'
$rdr = $cmd.ExecuteReader()
while ($rdr.Read()) {
    Write-Host "$($rdr['Id']) - $($rdr['Code']) - $($rdr['StartDate']) - $($rdr['EndDate'])"
}
$conn.Close()
