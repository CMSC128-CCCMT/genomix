using Genomix.Core.Entities;

namespace Genomix.Tests;

public class ToolPortTests
{
	[Theory]
	[InlineData(".FASTQ.GZ", "fastq.gz")]
	[InlineData("fasta", "fasta")]
	public void NormalizeFormat_CanonicalizesSupportedSuffixes(string input, string expected)
	{
		Assert.Equal(expected, ToolPort.NormalizeFormat(input));
	}

	[Theory]
	[InlineData("fastq..gz")]
	[InlineData("fast q")]
	[InlineData("fastq/")]
	public void NormalizeFormat_RejectsInvalidSuffixes(string input)
	{
		Assert.Null(ToolPort.NormalizeFormat(input));
	}

	[Fact]
	public void AcceptsFileName_MatchesCompoundExtensionAfterDottedBasename()
	{
		var port = new ToolPort("reads", "Reads", ["fastq.gz"]);

		Assert.True(port.AcceptsFileName("sample.part.fastq.gz"));
		Assert.False(port.AcceptsFileName("sample.part.fastq"));
	}

	[Fact]
	public void AcceptsFormat_EmptyFormatListAcceptsAnyOutput()
	{
		var port = new ToolPort("result", "Result", []);

		Assert.True(port.AcceptsFormat("custom"));
	}
}
