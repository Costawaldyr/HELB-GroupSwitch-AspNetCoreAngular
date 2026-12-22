using GroupSwitch.Business.AI;
using GroupSwitch.Business.AI.Settings.Interfaces;
using GroupSwitch.Business.AI.Settings.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GroupSwitch.Api.Settings;

// Keeps the settings an admin saved (including the API key) in one file outside the repository.
// The whole content is encrypted with ASP.NET Core Data Protection: the file is useless without the machine's key ring.
public class EncryptedFileAiSettingsStore : IAiSettingsStore
{
	private const string ProtectorPurpose = "GroupSwitch.AiSettings.v1";
	private const string DefaultFolderName = "GroupSwitch";
	private const string DefaultFileName = "ai-settings.bin";

	private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() },
	};

	private readonly SemaphoreSlim _fileLock = new(1, 1);
	private readonly IDataProtector _protector;
	private readonly ILogger<EncryptedFileAiSettingsStore> _logger;
	private readonly string _filePath;

	public EncryptedFileAiSettingsStore(IDataProtectionProvider dataProtectionProvider, IOptions<AiOptions> options, ILogger<EncryptedFileAiSettingsStore> logger)
	{
		_protector = dataProtectionProvider.CreateProtector(ProtectorPurpose);
		_logger = logger;
		_filePath = string.IsNullOrWhiteSpace(options.Value.SettingsPath)
			? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DefaultFolderName, DefaultFileName)
			: options.Value.SettingsPath;
	}

	public async Task<StoredAiSettings?> LoadAsync(CancellationToken cancellationToken)
	{
		await _fileLock.WaitAsync(cancellationToken);
		try
		{
			if (!File.Exists(_filePath))
			{
				return null;
			}

			byte[] protectedBytes = await File.ReadAllBytesAsync(_filePath, cancellationToken);

			return Deserialize(protectedBytes);
		}
		finally
		{
			_fileLock.Release();
		}
	}

	public async Task SaveAsync(StoredAiSettings settings, CancellationToken cancellationToken)
	{
		await _fileLock.WaitAsync(cancellationToken);
		try
		{
			string? folder = Path.GetDirectoryName(_filePath);
			if (!string.IsNullOrEmpty(folder))
			{
				Directory.CreateDirectory(folder);
			}

			byte[] protectedBytes = _protector.Protect(JsonSerializer.SerializeToUtf8Bytes(settings, JsonOptions));

			// Write then move: a crash never leaves a half-written settings file.
			string temporaryPath = _filePath + ".tmp";
			await File.WriteAllBytesAsync(temporaryPath, protectedBytes, cancellationToken);
			File.Move(temporaryPath, _filePath, overwrite: true);
		}
		finally
		{
			_fileLock.Release();
		}
	}

	public async Task DeleteAsync(CancellationToken cancellationToken)
	{
		await _fileLock.WaitAsync(cancellationToken);
		try
		{
			File.Delete(_filePath);
		}
		finally
		{
			_fileLock.Release();
		}
	}

	// An unreadable file (key ring lost, file edited) must not break the application: the configuration applies and the admin saves again.
	private StoredAiSettings? Deserialize(byte[] protectedBytes)
	{
		try
		{
			return JsonSerializer.Deserialize<StoredAiSettings>(_protector.Unprotect(protectedBytes), JsonOptions);
		}
		catch (Exception exception) when (exception is CryptographicException or JsonException)
		{
			_logger.LogWarning(exception, "The saved AI settings could not be read; the configured values are used instead.");
			return null;
		}
	}
}
