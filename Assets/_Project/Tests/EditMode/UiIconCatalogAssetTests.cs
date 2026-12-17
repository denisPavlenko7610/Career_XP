using CareerXP.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CareerXP.Tests
{
	public sealed class UiIconCatalogAssetTests
	{
		[Test]
		public void CatalogAsset_ResolvesLicensedTexturesByStableIds()
		{
			UiIconCatalog catalog = AssetDatabase.LoadAssetAtPath<UiIconCatalog>("Assets/_Project/UI/Icons/UiIconCatalog.asset");
			Assert.IsNotNull(catalog);

			string[] iconIds = { "learning", "housing", "health", "achievement" };
			string[] texturePaths =
			{
				"Assets/ThirdParty/UI/kenney_board-game-icons/PNG/Default (64px)/book_open.png",
				"Assets/ThirdParty/UI/kenney_board-game-icons/PNG/Default (64px)/structure_house.png",
				"Assets/ThirdParty/UI/kenney_board-game-icons/PNG/Default (64px)/suit_hearts.png",
				"Assets/ThirdParty/UI/kenney_board-game-icons/PNG/Default (64px)/award.png"
			};

			for (int index = 0; index < iconIds.Length; index++)
			{
				Texture2D expectedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePaths[index]);
				Assert.IsNotNull(expectedTexture, "The licensed texture must exist for " + iconIds[index]);

				VisualElement parent = new VisualElement();
				string elementName = "catalog-asset-test-" + iconIds[index];
				VisualElement icon = catalog.CreateIcon(parent, elementName, iconIds[index]);
				Image image = icon.Q<Image>(elementName + "-image");

				Assert.IsNotNull(image, "The catalog must create a texture image for " + iconIds[index]);
				Assert.AreSame(expectedTexture, image.image, "The catalog must map the stable id to its licensed texture");
			}
		}
	}
}