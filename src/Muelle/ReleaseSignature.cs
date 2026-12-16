// The signature of a release.
// Copyright (C) 2026 Gabriel Castiglia. Licensed under the GNU GPL, version 2 only.
// Date: November 25, 2026
// SPDX-License-Identifier: GPL-2.0-only

#nullable enable
using System;
using System.Security.Cryptography;
using System.Text;

/// <summary>An update installs itself, so before its setup is run the release must prove it was published by the author:
/// muelle-setup.exe.sigv2 is an ECDSA P-256 / SHA-256 signature (base64 of r||s, 64 bytes), made with one of
/// <see cref="Keys"/>, of the <see cref="Manifest"/> of the release: the program, the version and the SHA-256 of the
/// setup. So the setup of another program or of another version is refused too, although the author signed it. Anyone
/// may still download, install and share the programs; what the signature stops is an automatic update to a release
/// someone else put on the GitHub page (with the author's account stolen, for example).</summary>
internal static class ReleaseSignature
{
    /// <summary>The public keys accepted for a release: X||Y of a P-256 point (64 bytes), in base64.</summary>
    public static readonly string[] Keys =
    {
        "A6RpVoY34Wts4tIWkpmbD8BsdZrjb8GXnlS79HO90GfcAPr+dCWy96twq4qxdU8uWPDcJmgyp1UJIc2hLUbEiw==",
        "NE/n9pyImBDUa2NzbD1Yj1H8sVFtEyS4ohI5rWthYucqnl/jJLAin9GpIB6+HC0LCNDGPLx4CF8Crp77+6123g==",
    };

    /// <summary>This program in the manifest of a release.</summary>
    public const string Id = "muelle-windows";

    /// <summary>The text that is signed, in one line without a line end: "&lt;id&gt; &lt;version&gt; &lt;sha256&gt;", with the
    /// version without its "v" and the hash of the setup in lowercase hexadecimal.</summary>
    public static string Manifest(string version, byte[] sha256) => $"{Id} {version} {Convert.ToHexString(sha256).ToLowerInvariant()}";

    /// <summary>True if <paramref name="signature"/> is a valid signature, by one of <see cref="Keys"/>, of the setup of
    /// <paramref name="version"/> of this program whose hash is <paramref name="sha256"/>.</summary>
    public static bool ValidSetup(string version, byte[] sha256, string? signature) =>
        Valid(Encoding.UTF8.GetBytes(Manifest(version, sha256)), signature);

    /// <summary>True if <paramref name="signature"/> is a valid signature of exactly <paramref name="data"/> by one of
    /// <see cref="Keys"/>.</summary>
    public static bool Valid(byte[]? data, string? signature)
    {
        foreach (var k in Keys) if (Valid(data, signature, Convert.FromBase64String(k))) return true;
        return false;
    }

    /// <summary>The same, for one public key (X||Y, 64 bytes).</summary>
    public static bool Valid(byte[]? data, string? signature, byte[]? publicKey)
    {
        try
        {
            if (data == null || string.IsNullOrWhiteSpace(signature) || publicKey == null || publicKey.Length != 64) return false;
            var sig = Convert.FromBase64String(signature.Trim());
            if (sig.Length != 64) return false;
            using var ecdsa = ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = publicKey[..32], Y = publicKey[32..] },
            });
            return ecdsa.VerifyData(data, sig, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch { return false; }
    }
}
