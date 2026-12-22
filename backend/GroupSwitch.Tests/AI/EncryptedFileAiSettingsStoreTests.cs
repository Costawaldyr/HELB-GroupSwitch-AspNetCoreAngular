using GroupSwitch.Api.Settings;
using GroupSwitch.Business.AI;
using GroupSwitch.Business.AI.Settings.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GroupSwitch.Tests.AI
{
	public class EncryptedFileAiSettingsStoreTests : IDisposable
	{
		private const string SecretKey = "gsk_supersecretvalue0123456789";

		private readonly string folder = Path.Combine(Path.GetTempPath(), "groupswitch-tests-" + Guid.NewGuid());
		private readonly IDataProtectionProvider protectionProvider = new EphemeralDataProtectionProvider();

		[Fact]
		public async Task SaveAsync_Should_WriteAnEncryptedFile_That_LoadAsyncReads()
		{
			EncryptedFileAiSettingsStore store = CreateStore();

			await store.SaveAsync(new StoredAiSettings(AiProviderKind.Groq, "openai/gpt-oss-20b", SecretKey), CancellationToken.None);
			StoredAiSettings? loaded = await store.LoadAsync(CancellationToken.None);

			Assert.NotNull(loaded);
			Assert.Equal(AiProviderKind.Groq, loaded.Provider);
			Assert.Equal("openai/gpt-oss-20b", loaded.Model);
			Assert.Equal(SecretKey, loaded.ApiKey);
		}

		[Fact]
		public async Task SaveAsync_Should_NeverWriteTheKeyInPlainText()
		{
			await CreateStore().SaveAsync(new StoredAiSettings(AiProviderKind.Groq, "model", SecretKey), CancellationToken.None);

			string content = System.Text.Encoding.UTF8.GetString(await File.ReadAllBytesAsync(FilePath));

			Assert.DoesNotContain(SecretKey, content);
			Assert.DoesNotContain("supersecret", content);
		}

		[Fact]
		public async Task LoadAsync_Should_ReturnNull_When_NoFileExists()
		{
			Assert.Null(await CreateStore().LoadAsync(CancellationToken.None));
		}

		[Fact]
		public async Task LoadAsync_Should_ReturnNull_When_FileCannotBeDecrypted()
		{
			Directory.CreateDirectory(folder);
			await File.WriteAllBytesAsync(FilePath, [1, 2, 3, 4]);

			Assert.Null(await CreateStore().LoadAsync(CancellationToken.None));
		}

		[Fact]
		public async Task LoadAsync_Should_ReturnNull_When_FileWasProtectedWithAnotherKeyRing()
		{
			await CreateStore().SaveAsync(new StoredAiSettings(AiProviderKind.Groq, "model", SecretKey), CancellationToken.None);

			EncryptedFileAiSettingsStore otherMachine = CreateStore(new EphemeralDataProtectionProvider());

			Assert.Null(await otherMachine.LoadAsync(CancellationToken.None));
		}

		[Fact]
		public async Task DeleteAsync_Should_RemoveTheFile_And_NotFailWhenAbsent()
		{
			EncryptedFileAiSettingsStore store = CreateStore();
			await store.SaveAsync(new StoredAiSettings(AiProviderKind.Fake, "model", null), CancellationToken.None);

			await store.DeleteAsync(CancellationToken.None);
			await store.DeleteAsync(CancellationToken.None);

			Assert.False(File.Exists(FilePath));
		}

		private string FilePath => Path.Combine(folder, "ai-settings.bin");

		private EncryptedFileAiSettingsStore CreateStore(IDataProtectionProvider? provider = null)
		{
			return new EncryptedFileAiSettingsStore(
				provider ?? protectionProvider,
				Options.Create(new AiOptions { SettingsPath = FilePath }),
				NullLogger<EncryptedFileAiSettingsStore>.Instance);
		}

		public void Dispose()
		{
			if (Directory.Exists(folder))
			{
				Directory.Delete(folder, recursive: true);
			}
		}
	}
}
