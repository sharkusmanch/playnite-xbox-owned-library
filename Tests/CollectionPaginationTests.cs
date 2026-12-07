using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using XboxOwnedLibrary.Services;
using Xunit;

namespace XboxOwnedLibrary.Tests
{
    public class CollectionPaginationTests
    {
        private static CollectionItem Item(string id) =>
            new CollectionItem { productId = id, productKind = "Game", status = "Active", skuType = "Full" };

        [Fact]
        public async Task CollectsMoreThanFiftyPages()
        {
            const int totalPages = 90;
            var receivedTokens = new List<string>();

            var items = await OwnedLibraryClient.CollectPagesAsync((page, token) =>
            {
                receivedTokens.Add(token);
                var nextToken = page < totalPages ? $"token-{page}" : null;
                return Task.FromResult(new OwnedLibraryClient.CollectionsResponse
                {
                    items = new List<CollectionItem> { Item($"P{page}") },
                    continuationToken = nextToken
                });
            });

            Assert.Equal(totalPages, items.Count);
            Assert.Null(receivedTokens[0]);
            Assert.Equal("token-1", receivedTokens[1]);
            Assert.Equal("token-89", receivedTokens[89]);
        }

        [Fact]
        public async Task StopsWhenPageHasNoItems()
        {
            var pagesFetched = 0;

            var items = await OwnedLibraryClient.CollectPagesAsync((page, token) =>
            {
                pagesFetched++;
                return Task.FromResult(new OwnedLibraryClient.CollectionsResponse
                {
                    items = page == 1 ? new List<CollectionItem> { Item("P1") } : new List<CollectionItem>(),
                    continuationToken = $"token-{page}"
                });
            });

            Assert.Equal(2, pagesFetched);
            Assert.Single(items);
        }

        [Fact]
        public async Task ThrowsWhenContinuationTokenRepeats()
        {
            var pagesFetched = 0;

            var ex = await Assert.ThrowsAsync<Exception>(() => OwnedLibraryClient.CollectPagesAsync((page, token) =>
            {
                pagesFetched++;
                return Task.FromResult(new OwnedLibraryClient.CollectionsResponse
                {
                    items = new List<CollectionItem> { Item($"P{page}") },
                    continuationToken = "stuck-token"
                });
            }));

            Assert.Equal(2, pagesFetched);
            Assert.Contains("repeated a continuation token", ex.Message);
        }

        [Fact]
        public async Task ThrowsWhenItemListIsMissing()
        {
            var ex = await Assert.ThrowsAsync<Exception>(() => OwnedLibraryClient.CollectPagesAsync((page, token) =>
                Task.FromResult(new OwnedLibraryClient.CollectionsResponse { items = null })));

            Assert.Contains("no item list", ex.Message);
        }

        [Fact]
        public async Task ThrowsWhenMaxPagesExceeded()
        {
            var ex = await Assert.ThrowsAsync<Exception>(() => OwnedLibraryClient.CollectPagesAsync((page, token) =>
                Task.FromResult(new OwnedLibraryClient.CollectionsResponse
                {
                    items = new List<CollectionItem> { Item($"P{page}") },
                    continuationToken = $"token-{page}"
                }), maxPages: 3));

            Assert.Contains("more than 3 pages", ex.Message);
        }
    }
}
