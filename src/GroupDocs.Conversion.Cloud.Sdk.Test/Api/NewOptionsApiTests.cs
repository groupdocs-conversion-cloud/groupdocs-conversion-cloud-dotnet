// --------------------------------------------------------------------------------------------------------------------
// <copyright company="Aspose Pty Ltd">
//  Copyright (c) Aspose Pty Ltd
// </copyright>
// <summary>
//  Permission is hereby granted, free of charge, to any person obtaining a copy
//  of this software and associated documentation files (the "Software"), to deal
//  in the Software without restriction, including without limitation the rights
//  to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
//  copies of the Software, and to permit persons to whom the Software is
//  furnished to do so, subject to the following conditions:
// 
//  The above copyright notice and this permission notice shall be included in all
//  copies or substantial portions of the Software.
// 
//  THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
//  IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
//  FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
//  AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
//  LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
//  OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
//  SOFTWARE.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

using System.IO;
using System.Linq;
using System.Text;
using GroupDocs.Conversion.Cloud.Sdk.Client;
using GroupDocs.Conversion.Cloud.Sdk.Model;
using GroupDocs.Conversion.Cloud.Sdk.Model.Requests;
using GroupDocs.Conversion.Cloud.Sdk.Test.Api.Internal;

namespace GroupDocs.Conversion.Cloud.Sdk.Test.Api
{
    using NUnit.Framework;

    /// <summary>
    /// Options added in GroupDocs.Conversion Cloud v26.12
    /// </summary>
    public class NewOptionsApiTests : BaseApiTest
    {
        private const string OutputFolder = "converted/new-options";

        // DocLang

        [TestCase("dclg")]
        [TestCase("dclx")]
        public void ConvertToDocLangTest(string format)
        {
            var result = Convert(TestFiles.OnePageDocx.FullName, format, $"{OutputFolder}/{format}",
                convertOptions: new DocLangConvertOptions { IncludeLocations = true });

            Assert.AreEqual("one-page." + format, result[0].Name);
            Assert.Greater(result[0].Size, 0);
        }

        [TestCase("dclg", "pdf")]
        [TestCase("dclg", "md")]
        [TestCase("dclx", "docx")]
        public void ConvertFromDocLangTest(string docLang, string format)
        {
            var docLangResult = Convert(TestFiles.OnePageDocx.FullName, docLang, $"{OutputFolder}/{docLang}");

            var back = Convert(docLangResult[0].Path, format, $"{OutputFolder}/{docLang}-{format}",
                new DocLangLoadOptions());

            Assert.Greater(back[0].Size, 0);
            StringAssert.EndsWith("." + format, back[0].Name);
        }

        [Test]
        public void DocLangArchiveWithPageImagesIsLargerTest()
        {
            var plain = Convert(TestFiles.OnePageDocx.FullName, "dclx", $"{OutputFolder}/dclx-plain");
            var withImages = Convert(TestFiles.OnePageDocx.FullName, "dclx", $"{OutputFolder}/dclx-images",
                convertOptions: new DocLangConvertOptions { IncludePageImages = true });

            Assert.Greater(withImages[0].Size, plain[0].Size);
        }

        [Test]
        public void DocLangMarkupWithPageImagesIsRejectedTest()
        {
            var ex = Assert.Throws<ApiException>(() =>
                Convert(TestFiles.OnePageDocx.FullName, "dclg", $"{OutputFolder}/dclg-invalid",
                    convertOptions: new DocLangConvertOptions { IncludePageImages = true }));

            Assert.AreEqual(400, ex.ErrorCode, ex.Message);
        }

        // Markdown

        [Test]
        public void MarkdownImagesAsSeparateFilesTest()
        {
            var folder = $"{OutputFolder}/md-images";
            var result = Convert(TestFiles.OnePageDocx.FullName, "md", folder,
                convertOptions: new WordProcessingConvertOptions
                {
                    MarkdownOptions = new MarkdownConvertOptions { ExportImagesAsBase64 = false }
                });

            Assert.AreEqual("one-page.md", result[0].Name);
            var images = result.Skip(1).ToList();
            Assert.IsNotEmpty(images);

            var markdown = DownloadText(result[0].Path);
            StringAssert.DoesNotContain("data:image", markdown);
            foreach (var image in images)
            {
                StringAssert.IsMatch(@"^one-page-image\d+\.\w+$", image.Name);
                StringAssert.Contains(image.Name, markdown);
            }
        }

        [Test]
        public void MarkdownImagesAsBase64Test()
        {
            var result = Convert(TestFiles.OnePageDocx.FullName, "md", $"{OutputFolder}/md-base64",
                convertOptions: new WordProcessingConvertOptions
                {
                    MarkdownOptions = new MarkdownConvertOptions { ExportImagesAsBase64 = true }
                });

            Assert.AreEqual(1, result.Count);
            StringAssert.Contains("data:image", DownloadText(result[0].Path));
        }

        // Email

        [Test]
        public void EmailMergeAttachmentsGivesOnePdfTest()
        {
            var result = Convert(TestFiles.EmailWithAttachments.FullName, "pdf", $"{OutputFolder}/email-merged",
                new EmailLoadOptions
                {
                    MergeAttachments = true,
                    PageLayout = EmailLoadOptions.PageLayoutEnum.ScaleToPageWidth
                });

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual("with-attachments.pdf", result[0].Name);
        }

        [Test]
        public void EmailMergeAttachmentsToDocxIsRejectedTest()
        {
            var ex = Assert.Throws<ApiException>(() =>
                Convert(TestFiles.EmailWithAttachments.FullName, "docx", $"{OutputFolder}/email-merged-invalid",
                    new EmailLoadOptions { MergeAttachments = true }));

            Assert.AreEqual(400, ex.ErrorCode, ex.Message);
        }

        // Presentation slideshow

        [Test]
        public void SlideShowIsOneSelfContainedPageTest()
        {
            var result = Convert(TestFiles.PptxWithNotes.FullName, "html", $"{OutputFolder}/slideshow",
                convertOptions: new WebConvertOptions { SlideShow = true });

            Assert.AreEqual(1, result.Count);
            StringAssert.Contains("<script", DownloadText(result[0].Path).ToLowerInvariant());
        }

        [Test]
        public void SlideShowWithUsePdfIsRejectedTest()
        {
            var ex = Assert.Throws<ApiException>(() =>
                Convert(TestFiles.PptxWithNotes.FullName, "html", $"{OutputFolder}/slideshow-invalid",
                    convertOptions: new WebConvertOptions { SlideShow = true, UsePdf = true }));

            Assert.AreEqual(400, ex.ErrorCode, ex.Message);
        }

        // CAD

        [Test]
        public void CadLayoutScopeLimitsTheOutputTest()
        {
            StoredConvertedResult ConvertScope(CadLoadOptions.LayoutScopeEnum scope)
            {
                var result = Convert(TestFiles.DwgThreeLayouts.FullName, "pdf", $"{OutputFolder}/cad-{scope}",
                    new CadLoadOptions { LayoutScope = scope });
                Assert.AreEqual(1, result.Count);
                return result[0];
            }

            var model = ConvertScope(CadLoadOptions.LayoutScopeEnum.Model);
            var both = ConvertScope(CadLoadOptions.LayoutScopeEnum.Both);

            Assert.Less(model.Size, both.Size);
        }

        // SVG

        [Test]
        public void SvgLoadOptionsAreAppliedTest()
        {
            const string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"100\" height=\"50\">" +
                               "<rect width=\"100\" height=\"50\" fill=\"red\"/></svg>";
            var loadOptions = new SvgLoadOptions
            {
                Format = "svg",
                MinimumWidth = 1600,
                MinimumHeight = 800,
                SkipExternalResources = true
            };

            var request = new ConvertDocumentDirectRequest("png", new MemoryStream(Encoding.UTF8.GetBytes(svg)),
                null, null, loadOptions);
            var result = ConvertApi.ConvertDocumentDirect(request);

            var png = ReadAll(result);
            Assert.AreEqual("PNG", Encoding.ASCII.GetString(png, 1, 3));
            // IHDR starts at byte 16: width is a big-endian 32-bit integer.
            var width = (png[16] << 24) | (png[17] << 16) | (png[18] << 8) | png[19];
            Assert.GreaterOrEqual(width, 1600);
        }

        // Serialization of the new properties

        [Test]
        public void NewPropertiesAreSerializedTest()
        {
            var settings = new ConvertSettings
            {
                FilePath = "a.dwg",
                Format = "html",
                LoadOptions = new CadLoadOptions { LayoutScope = CadLoadOptions.LayoutScopeEnum.Layouts },
                ConvertOptions = new WebConvertOptions { SlideShow = true }
            };
            var json = SerializationHelper.Serialize(settings);
            StringAssert.Contains("\"LayoutScope\":\"Layouts\"", json);
            StringAssert.Contains("\"SlideShow\":true", json);

            StringAssert.Contains("\"SkipExternalResources\":false",
                SerializationHelper.Serialize(new FinanceLoadOptions { SkipExternalResources = false }));
            StringAssert.Contains("\"SkipExternalResources\":false",
                SerializationHelper.Serialize(new ThreeDLoadOptions { SkipExternalResources = false }));

            var emailJson = SerializationHelper.Serialize(new EmailLoadOptions
            {
                MergeAttachments = true,
                PageLayout = EmailLoadOptions.PageLayoutEnum.ScaleToPageHeight
            });
            StringAssert.Contains("\"MergeAttachments\":true", emailJson);
            StringAssert.Contains("\"PageLayout\":\"ScaleToPageHeight\"", emailJson);

            var wordJson = SerializationHelper.Serialize(new WordProcessingConvertOptions
            {
                MarkdownOptions = new MarkdownConvertOptions { ExportImagesAsBase64 = false }
            });
            StringAssert.Contains("\"MarkdownOptions\":{\"ExportImagesAsBase64\":false}", wordJson);

            var docLangJson = SerializationHelper.Serialize(new DocLangConvertOptions
            {
                IncludeLocations = false,
                IncludePageImages = true
            });
            StringAssert.Contains("\"IncludeLocations\":false", docLangJson);
            StringAssert.Contains("\"IncludePageImages\":true", docLangJson);

            var svgJson = SerializationHelper.Serialize(new SvgLoadOptions { MinimumWidth = 10, CropToContentBounds = true });
            StringAssert.Contains("\"MinimumWidth\":10", svgJson);
            StringAssert.Contains("\"CropToContentBounds\":true", svgJson);
        }

        // Helpers

        private System.Collections.Generic.List<StoredConvertedResult> Convert(string filePath, string format,
            string outputPath, LoadOptions loadOptions = null, ConvertOptions convertOptions = null)
        {
            var settings = new ConvertSettings
            {
                FilePath = filePath,
                Format = format,
                OutputPath = outputPath,
                LoadOptions = loadOptions,
                ConvertOptions = convertOptions
            };

            var result = ConvertApi.ConvertDocument(new ConvertDocumentRequest(settings));

            Assert.NotNull(result);
            Assert.Greater(result.Count, 0, $"{filePath} -> {format}");
            return result;
        }

        private string DownloadText(string path)
        {
            using (var stream = FileApi.DownloadFile(new DownloadFileRequest(path)))
            using (var reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }

        private static byte[] ReadAll(Stream stream)
        {
            using (var memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }
    }
}
