using System.Globalization;
using System.Net;

using ConsoleAppFramework;

using CsvHelper;
using CsvHelper.Configuration;

using Database.Tables;

using DataBase;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HomeDashboardBatch.Tasks.Network;

public class NetworkTask(
	ILogger<NetworkTask> logger,
	HomeServerDbContext db) {
	private const string OuiCsvUrl = "https://standards-oui.ieee.org/oui/oui.csv";
	private readonly ILogger _logger = logger;
	private readonly HomeServerDbContext _db = db;

	/// <summary>
	/// IEEEからOUIベンダーリストを取得し、データベースを更新する。
	/// </summary>
	/// <returns>実行結果</returns>
	[Command("update-oui")]
	public async Task<int> UpdateOui(CancellationToken cancellationToken = default) {
		this._logger.LogInformation("ベンダーリストの更新開始");

		using var handler = new HttpClientHandler {
			AutomaticDecompression = DecompressionMethods.All
		};
		using var client = new HttpClient(handler) {
			Timeout = TimeSpan.FromMinutes(2)
		};
		client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");

		using var response = await client.GetAsync(OuiCsvUrl, cancellationToken);
		if (!response.IsSuccessStatusCode) {
			throw new BatchException($"OUI CSV取得エラー statusCode={response.StatusCode} url={OuiCsvUrl}");
		}

		var csvByteArray = await response.Content.ReadAsByteArrayAsync(cancellationToken);
		this._logger.LogInformation("ベンダーリストのダウンロード完了[{bytes}]bytes", csvByteArray.Length);

		using var stream = new MemoryStream(csvByteArray);
		using var reader = new StreamReader(stream);
		using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture));
		var records = csv.GetRecords<MacAddressVendor>()
			.Where(x => !string.IsNullOrWhiteSpace(x.Assignment))
			.GroupBy(x => x.Assignment)
			.Select(x => x.First())
			.ToArray();

		if (records.Length == 0) {
			throw new BatchException("OUI CSVから有効なレコードを取得できませんでした。");
		}

		await using var transaction = await this._db.Database.BeginTransactionAsync(cancellationToken);
		await this._db.MacAddressVendors.ExecuteDeleteAsync(cancellationToken);
		this._logger.LogInformation("ベンダーリストDBクリア");

		await this._db.MacAddressVendors.AddRangeAsync(records, cancellationToken);
		await this._db.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync(cancellationToken);

		this._logger.LogInformation("ベンダーリストの更新完了[{length}]件", records.Length);
		return 0;
	}
}
