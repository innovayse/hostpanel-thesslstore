namespace Innovayse.Hostpanel.Plugins.TheSslStore.Tests.Support;

/// <summary>A certificate chain generated for one test run: a leaf, the intermediate that issued it and the self signed root.</summary>
/// <param name="LeafPem">The leaf certificate in PEM form.</param>
/// <param name="IntermediatePem">The intermediate certificate in PEM form.</param>
/// <param name="RootPem">The root certificate in PEM form.</param>
/// <param name="LeafSerial">The serial number of the leaf in upper case hexadecimal.</param>
/// <param name="NotBefore">The start of validity of the leaf.</param>
/// <param name="NotAfter">The end of validity of the leaf.</param>
internal sealed record TestChain(string LeafPem, string IntermediatePem, string RootPem, string LeafSerial, DateTimeOffset NotBefore, DateTimeOffset NotAfter);
