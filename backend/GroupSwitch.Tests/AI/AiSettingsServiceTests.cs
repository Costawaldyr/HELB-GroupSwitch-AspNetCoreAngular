using GroupSwitch.Business.AI;
using GroupSwitch.Business.AI.Providers.Groq;
using GroupSwitch.Business.AI.Settings.Exceptions;
using GroupSwitch.Business.AI.Settings.Interfaces;
using GroupSwitch.Business.AI.Settings.Models;
using GroupSwitch.Business.AI.Settings.Services;
using Microsoft.Extensions.Options;

namespace GroupSwitch.Tests.AI
{
	public class AiSettingsServiceTests
	{
		private const string ValidKey = "gsk_abcdefghijklmnopqrstuvwxyz0123456789";

		private readonly InMemoryStore store = new();

		[Fact]
		public async Task GetAsync_Should_UseConfiguration_When_NothingWasSaved()
		{
			EffectiveAiSettings settings = await CreateService(mode: "Groq", configuredKey: ValidKey).GetAsync(CancellationToken.None);

			Assert.Equal(AiProviderKind.Groq, settings.Provider);
			Assert.Equal(AiKeySource.Configuration, settings.KeySource);
			Assert.False(settings.IsStored);
		}

		[Fact]
		public async Task GetAsync_Should_DefaultToFake_When_ModeIsUnknown()
		{
			EffectiveAiSettings settings = await CreateService(mode: "Nonsense").GetAsync(CancellationToken.None);

			Assert.Equal(AiProviderKind.Fake, settings.Provider);
			Assert.Equal(AiKeySource.None, settings.KeySource);
		}

		[Fact]
		public async Task UpdateAsync_Should_StoreSettings_And_ReturnThemAsStored()
		{
			EffectiveAiSettings settings = await CreateService().UpdateAsync(AiProviderKind.Groq, "openai/gpt-oss-20b", ValidKey, CancellationToken.None);

			Assert.True(settings.IsStored);
			Assert.Equal(AiKeySource.Stored, settings.KeySource);
			Assert.Equal(AiProviderKind.Groq, settings.Provider);
			Assert.Equal(ValidKey, store.Saved!.ApiKey);
		}

		[Fact]
		public async Task UpdateAsync_Should_KeepStoredKey_When_NoNewKeyIsGiven()
		{
			AiSettingsService service = CreateService();
			await service.UpdateAsync(AiProviderKind.Groq, "model-a", ValidKey, CancellationToken.None);

			await service.UpdateAsync(AiProviderKind.Groq, "model-b", null, CancellationToken.None);

			Assert.Equal(ValidKey, store.Saved!.ApiKey);
			Assert.Equal("model-b", store.Saved.Model);
		}

		[Fact]
		public async Task UpdateAsync_Should_NotCopyTheConfiguredKeyIntoTheStore()
		{
			await CreateService(configuredKey: ValidKey).UpdateAsync(AiProviderKind.Groq, "model-a", null, CancellationToken.None);

			Assert.Null(store.Saved!.ApiKey);
		}

		[Fact]
		public async Task UpdateAsync_Should_Refuse_When_GroqHasNoKeyAnywhere()
		{
			await Assert.ThrowsAsync<InvalidAiSettingsException>(() =>
				CreateService().UpdateAsync(AiProviderKind.Groq, "model-a", null, CancellationToken.None));

			Assert.Null(store.Saved);
		}

		[Theory]
		[InlineData("<gsk_abcdefghijklmnopqrstuvwxyz>")]
		[InlineData("gsk_abc def")]
		[InlineData("\"gsk_abcdefghij\"")]
		[InlineData("sk-not-a-groq-key-from-another-site")]
		public async Task UpdateAsync_Should_RejectMalformedKeys(string key)
		{
			await Assert.ThrowsAsync<InvalidAiSettingsException>(() =>
				CreateService().UpdateAsync(AiProviderKind.Groq, "model-a", key, CancellationToken.None));

			Assert.Null(store.Saved);
		}

		[Theory]
		[InlineData("")]
		[InlineData("   ")]
		[InlineData("model with spaces")]
		[InlineData("model;drop")]
		public async Task UpdateAsync_Should_RejectInvalidModelNames(string model)
		{
			await Assert.ThrowsAsync<InvalidAiSettingsException>(() =>
				CreateService().UpdateAsync(AiProviderKind.Fake, model, null, CancellationToken.None));
		}

		[Fact]
		public async Task ResetAsync_Should_DeleteStoredSettings_And_FallBackToConfiguration()
		{
			AiSettingsService service = CreateService(mode: "Fake");
			await service.UpdateAsync(AiProviderKind.Groq, "model-a", ValidKey, CancellationToken.None);

			EffectiveAiSettings settings = await service.ResetAsync(CancellationToken.None);

			Assert.Null(store.Saved);
			Assert.False(settings.IsStored);
			Assert.Equal(AiProviderKind.Fake, settings.Provider);
		}

		[Fact]
		public void MaskKey_Should_ShowOnlyTheEnds_And_HideShortKeys()
		{
			Assert.Equal("gsk_…6789", EffectiveAiSettings.MaskKey(ValidKey));
			Assert.Equal("••••", EffectiveAiSettings.MaskKey("short"));
			Assert.Null(EffectiveAiSettings.MaskKey(null));
			Assert.DoesNotContain("abcdefghij", EffectiveAiSettings.MaskKey(ValidKey)!);
		}

		private AiSettingsService CreateService(string mode = "Fake", string configuredKey = "")
		{
			return new AiSettingsService(
				store,
				Options.Create(new AiOptions { Mode = mode }),
				Options.Create(new GroqOptions { ApiKey = configuredKey, Model = "default-model" }));
		}

		private sealed class InMemoryStore : IAiSettingsStore
		{
			public StoredAiSettings? Saved { get; private set; }

			public Task<StoredAiSettings?> LoadAsync(CancellationToken cancellationToken) => Task.FromResult(Saved);

			public Task SaveAsync(StoredAiSettings settings, CancellationToken cancellationToken)
			{
				Saved = settings;
				return Task.CompletedTask;
			}

			public Task DeleteAsync(CancellationToken cancellationToken)
			{
				Saved = null;
				return Task.CompletedTask;
			}
		}
	}
}
