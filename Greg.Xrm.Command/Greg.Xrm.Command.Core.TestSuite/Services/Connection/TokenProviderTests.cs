using Greg.Xrm.Command.Services.Connection;

namespace Greg.Xrm.Command.Services.Connection;

[TestClass]
public class TokenProviderTests
{
	[TestMethod]
	public void BuildScopes_UsesResourceDefaultScopeWithoutDoubleSlash()
	{
		var scopes = TokenProvider.BuildScopes("https://management.azure.com/");

		CollectionAssert.AreEqual(new[] { "https://management.azure.com/.default" }, scopes);
	}

	[TestMethod]
	public void BuildScopes_UsesManagementResourceAsOpaqueAuthorityInput()
	{
		var scopes = TokenProvider.BuildScopes("https://management.azure.com");

		CollectionAssert.AreEqual(new[] { "https://management.azure.com/.default" }, scopes);
	}

	[TestMethod]
	public async Task GetTokenAsync_PreCancelledRequestDoesNotReadConnection()
	{
		var repository = new Mock<IOrganizationServiceRepository>(MockBehavior.Strict);
		var provider = new TokenProvider(repository.Object, new Mock<IOutput>().Object);
		using var cancellation = new CancellationTokenSource();
		cancellation.Cancel();

		await Assert.ThrowsAsync<OperationCanceledException>(
			() => provider.GetTokenAsync("https://management.azure.com", cancellation.Token));

		repository.VerifyNoOtherCalls();
	}

	[TestMethod]
	public async Task GetTokenAsync_ForwardsCancellationToConnectionRead()
	{
		var repository = new Mock<IOrganizationServiceRepository>(MockBehavior.Strict);
		var provider = new TokenProvider(repository.Object, new Mock<IOutput>().Object);
		using var cancellation = new CancellationTokenSource();
		repository.Setup(x => x.GetConnectionStringAsync(null, cancellation.Token))
			.ReturnsAsync((string?)null);

		var result = await provider.GetTokenAsync("https://management.azure.com", cancellation.Token);

		Assert.IsNull(result);
		repository.Verify(x => x.GetConnectionStringAsync(null, cancellation.Token), Times.Once);
		repository.VerifyNoOtherCalls();
	}
}
