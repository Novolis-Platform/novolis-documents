using Novolis.Documents;
using Novolis.Documents.Layout;
using TUnit.Core;

namespace Novolis.Documents.Unit;

public sealed class SectionLayoutTests
{
    [Test]
    public async Task Semantic_document_uses_first_body_and_last_page_kinds()
    {
        var document = Document.Create("Semantic")
            .FirstPage(page => page.Section(section => section.Heading("Invoice", 1)))
            .Section(section => section.Text("Body"))
            .LastPage(page => page.Section(section => section.Text("Closing")))
            .Toc()
            .Build();

        var plan = DocumentPaginator.Paginate(document, new FakeTextMeasurer());

        await Assert.That(plan.Pages.Select(static page => page.Kind))
            .IsEquivalentTo([PageKind.First, PageKind.Body, PageKind.Last]);
        await Assert.That(plan.TocEntries).IsEquivalentTo(
            [new TocEntry("Invoice", 1, 1)]);
        await Assert.That(plan.Pages.SelectMany(static page => page.Blocks)).IsEmpty();
        await Assert.That(plan.Pages.SelectMany(static page => page.Fragments)).IsNotEmpty();
    }

    [Test]
    public async Task Semantic_table_splits_between_rows_and_repeats_header()
    {
        var rows = Enumerable.Range(1, 160)
            .Select(static number => new TableRow(
                [
                    new TableCell(number.ToString()),
                    new TableCell(new string('x', 80)),
                ]))
            .ToArray();
        var document = new Document
        {
            Meta = new DocumentMeta { Title = "Table" },
            Setup = new PageSetup
            {
                Trim = TrimPresets.Inch6x9,
                Margin = TrimPresets.DefaultMargin,
            },
            Typography = new Typography { TableFontSizePt = 9f },
            Sections =
            [
                new TableSection(
                    [
                        new TableColumn(new ColumnWidth.Weight(1f)),
                        new TableColumn(new ColumnWidth.Weight(3f)),
                    ],
                    rows,
                    new TableOptions
                    {
                        Header = new TableRow("No.", "Description"),
                        RepeatHeader = true,
                    }),
            ],
        };

        var plan = DocumentPaginator.Paginate(document, new FakeTextMeasurer());
        var fragments = plan.Pages
            .SelectMany(static page => page.Fragments)
            .Select(static placed => placed.Fragment)
            .OfType<TableFragment>()
            .ToArray();

        await Assert.That(fragments.Length).IsGreaterThan(1);
        await Assert.That(fragments.Skip(1).All(static fragment => fragment.HasRepeatedHeader))
            .IsTrue();
        await Assert.That(fragments.Skip(1).All(fragment =>
                fragment.ColumnWidths.SequenceEqual(fragments[0].ColumnWidths)))
            .IsTrue();
        await Assert.That(fragments.SelectMany(static fragment => fragment.Rows).Count)
            .IsEqualTo(rows.Length);
        await Assert.That(fragments.SelectMany(static fragment => fragment.Rows)
                .Select(static row => row.Cells[0].Contents.OfType<Text>().Single().Value))
            .IsEquivalentTo(Enumerable.Range(1, rows.Length).Select(static value => value.ToString()));
    }

    [Test]
    public async Task Oversized_table_row_returns_typed_failure()
    {
        var document = new Document
        {
            Meta = new DocumentMeta { Title = "Oversized" },
            Setup = new PageSetup
            {
                Trim = TrimPresets.Inch6x9,
                Margin = TrimPresets.DefaultMargin,
            },
            Typography = new Typography(),
            Sections =
            [
                new TableSection(
                    [new TableColumn(new ColumnWidth.Weight(1f))],
                    [new TableRow([new TableCell(new string('x', 100_000))])],
                    new TableOptions
                    {
                        Header = new TableRow("Description"),
                    }),
            ],
        };

        var aggregate = Assert.Throws<LayoutFailures>(
            () => DocumentPaginator.Paginate(document, new FakeTextMeasurer()));

        var failure = aggregate!.Failures.Single();
        await Assert.That(failure.Kind).IsEqualTo(LayoutFailureKind.TableRowTooLarge);
        await Assert.That(failure.Code).IsEqualTo("table-row-too-large");
        await Assert.That(failure.RowIndex).IsEqualTo(0);
    }

    [Test]
    public async Task Short_box_defers_to_next_page_when_remaining_space_is_tight()
    {
        var filler = new string('x', 2_400);
        var document = new Document
        {
            Meta = new DocumentMeta { Title = "Callout defer" },
            Setup = new PageSetup
            {
                Trim = TrimPresets.Inch6x9,
                Margin = TrimPresets.DefaultMargin,
            },
            Typography = new Typography { BodyFontSizePt = 11f, LineHeight = 1.4f },
            Sections =
            [
                new Section([new Text(filler)]),
                new Box([new Text("Note: short callout")])
                {
                    Origin = new ContentOrigin(BlockKind: "callout", BlockIndex: 1),
                },
            ],
        };

        var plan = DocumentPaginator.Paginate(document, new FakeTextMeasurer());
        var boxPages = plan.Pages
            .Where(static page => page.Fragments.Any(static placed => placed.Fragment is BoxFragment))
            .ToArray();

        await Assert.That(plan.Pages.Count).IsGreaterThan(1);
        await Assert.That(boxPages.Length).IsEqualTo(1);
        await Assert.That(boxPages[0].Number).IsGreaterThan(1);
    }

    [Test]
    public async Task Tall_code_block_splits_across_pages()
    {
        var lines = string.Join('\n', Enumerable.Repeat("code line that wraps the page", 200));
        var document = new Document
        {
            Meta = new DocumentMeta { Title = "Tall code" },
            Setup = new PageSetup
            {
                Trim = TrimPresets.Inch6x9,
                Margin = TrimPresets.DefaultMargin,
            },
            Typography = new Typography { BodyFontSizePt = 11f, CodeFontFamily = "Consolas" },
            Sections =
            [
                new Section(
                [
                    new Code(lines, "text")
                    {
                        Origin = new ContentOrigin(BlockKind: "code-fence", BlockIndex: 0),
                    },
                ]),
            ],
        };

        var plan = DocumentPaginator.Paginate(document, new FakeTextMeasurer());
        await Assert.That(plan.Pages.Count).IsGreaterThan(1);
        var codeFragments = plan.Pages
            .SelectMany(static page => page.Fragments)
            .Select(static placed => placed.Fragment)
            .OfType<FlowFragment>()
            .SelectMany(static fragment => fragment.Contents.OfType<Code>())
            .ToArray();
        await Assert.That(codeFragments.Length).IsGreaterThan(1);
        await Assert.That(string.Join('\n', codeFragments.Select(static c => c.Source)))
            .IsEqualTo(lines);
    }

    [Test]
    public async Task Oversized_box_reports_measured_page_body_and_remaining()
    {
        var document = new Document
        {
            Meta = new DocumentMeta { Title = "Oversized box" },
            Setup = new PageSetup
            {
                Trim = TrimPresets.Inch6x9,
                Margin = TrimPresets.DefaultMargin,
            },
            Typography = new Typography(),
            Sections =
            [
                new Box([new Text(new string('x', 100_000))])
                {
                    Origin = new ContentOrigin(
                        Path: "notes.md",
                        StartLine: 4,
                        EndLine: 6,
                        BlockKind: "callout",
                        BlockIndex: 0),
                },
            ],
        };

        var aggregate = Assert.Throws<LayoutFailures>(
            () => DocumentPaginator.Paginate(document, new FakeTextMeasurer()));
        var failure = aggregate!.Failures.Single();

        await Assert.That(failure.Kind).IsEqualTo(LayoutFailureKind.SectionTooLarge);
        await Assert.That(failure.Code).IsEqualTo("section-too-large");
        await Assert.That(failure.MeasuredHeightPt).IsGreaterThan(failure.PageBodyHeightPt);
        await Assert.That(failure.RemainingHeightPt).IsEqualTo(failure.PageBodyHeightPt);
        await Assert.That(failure.Origin!.Path).IsEqualTo("notes.md");
        await Assert.That(failure.Origin.BlockKind).IsEqualTo("callout");
        await Assert.That(failure.Message).Contains("measured=");
        await Assert.That(failure.Message).Contains("page-body=");
        await Assert.That(failure.Message).Contains("remaining=");
    }

    [Test]
    public async Task Table_resolves_fixed_auto_and_weighted_widths_once()
    {
        var table = new TableSection(
            [
                new TableColumn(ColumnWidth.FixedPoints(72f)),
                new TableColumn(ColumnWidth.AutoSize()),
                new TableColumn(ColumnWidth.WeightBy(1f)),
            ],
            [new TableRow("1", "Automatic description", "Amount")],
            new TableOptions
            {
                Header = new TableRow("No.", "Description", "Total"),
            });
        var document = new Document
        {
            Meta = new DocumentMeta { Title = "Widths" },
            Setup = new PageSetup
            {
                Trim = TrimPresets.Inch6x9,
                Margin = TrimPresets.DefaultMargin,
            },
            Typography = new Typography(),
            Sections = [table],
        };

        var fragment = DocumentPaginator.Paginate(document, new FakeTextMeasurer())
            .Pages
            .SelectMany(static page => page.Fragments)
            .Select(static placed => placed.Fragment)
            .OfType<TableFragment>()
            .Single();

        await Assert.That(fragment.ColumnWidths.Count).IsEqualTo(3);
        await Assert.That(fragment.ColumnWidths[0]).IsEqualTo(72f);
        await Assert.That(fragment.ColumnWidths[1]).IsGreaterThan(0f);
        await Assert.That(fragment.ColumnWidths[2]).IsGreaterThan(0f);
    }

    [Test]
    public async Task Table_can_disable_header_repetition_without_losing_rows()
    {
        var rows = Enumerable.Range(1, 140)
            .Select(static number => new TableRow(number.ToString(), new string('x', 80)))
            .ToArray();
        var document = new Document
        {
            Meta = new DocumentMeta { Title = "No repeat" },
            Setup = new PageSetup
            {
                Trim = TrimPresets.Inch6x9,
                Margin = TrimPresets.DefaultMargin,
            },
            Typography = new Typography(),
            Sections =
            [
                new TableSection(
                    [
                        new TableColumn(ColumnWidth.WeightBy(1f)),
                        new TableColumn(ColumnWidth.WeightBy(3f)),
                    ],
                    rows,
                    new TableOptions
                    {
                        Header = new TableRow("No.", "Description"),
                        RepeatHeader = false,
                    }),
            ],
        };

        var fragments = DocumentPaginator.Paginate(document, new FakeTextMeasurer())
            .Pages
            .SelectMany(static page => page.Fragments)
            .Select(static placed => placed.Fragment)
            .OfType<TableFragment>()
            .ToArray();

        await Assert.That(fragments.Length).IsGreaterThan(1);
        await Assert.That(fragments[0].Header).IsNotNull();
        await Assert.That(fragments.Skip(1).All(static fragment => fragment.Header is null))
            .IsTrue();
        await Assert.That(fragments.SelectMany(static fragment => fragment.Rows).Count)
            .IsEqualTo(rows.Length);
    }

    [Test]
    public async Task Nested_headings_become_a_nested_pdf_outline()
    {
        var document = Document.Create("Reference")
            .Toc()
            .Section(section => section
                .Heading("Places", 1)
                .Heading("Ships", 2)
                .Heading("Calypso", 3)
                .Heading("Bridge", 4)
                .Heading("Stations", 5)
                .Heading("Helm", 6)
                .Text("Bridge notes."))
            .Build();

        var plan = DocumentPaginator.Paginate(document, new FakeTextMeasurer());
        await Assert.That(plan.TocEntries.Select(static entry => (entry.Title, entry.Level)))
            .IsEquivalentTo([("Places", 1), ("Ships", 2), ("Calypso", 3), ("Bridge", 4), ("Stations", 5), ("Helm", 6)]);

        var outline = PdfDocument.From(document.Meta, plan).Outlines;
        await Assert.That(outline.Count).IsEqualTo(1);
        await Assert.That(outline[0].Title).IsEqualTo("Places");
        var ships = outline[0].Children ?? [];
        await Assert.That(ships.Count).IsEqualTo(1);
        await Assert.That(ships[0].Title).IsEqualTo("Ships");
        var calypso = ships[0].Children ?? [];
        await Assert.That(calypso.Count).IsEqualTo(1);
        await Assert.That(calypso[0].Title).IsEqualTo("Calypso");
        var bridge = calypso[0].Children ?? [];
        await Assert.That(bridge.Count).IsEqualTo(1);
        await Assert.That(bridge[0].Title).IsEqualTo("Bridge");
        var stations = bridge[0].Children ?? [];
        await Assert.That(stations.Count).IsEqualTo(1);
        await Assert.That(stations[0].Title).IsEqualTo("Stations");
        var helm = stations[0].Children ?? [];
        await Assert.That(helm.Count).IsEqualTo(1);
        await Assert.That(helm[0].Title).IsEqualTo("Helm");
    }
}
