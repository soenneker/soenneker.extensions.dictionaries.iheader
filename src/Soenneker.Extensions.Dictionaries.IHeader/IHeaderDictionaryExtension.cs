using System;
﻿using System.Buffers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

namespace Soenneker.Extensions.Dictionaries.IHeader;

/// <summary>
/// A collection of helpful IHeaderDictionary extension methods
/// </summary>
public static class IHeaderDictionaryExtension
{
    [ThreadStatic]
    private static (ArrayBufferWriter<byte> Buffer, Utf8JsonWriter Writer) _cached;

    /// <summary>
    /// Converts headers to a compact JSON string without LINQ allocations.
    /// </summary>
    /// <returns>Converts headers to a compact JSON string without LINQ allocations.</returns>
    public static string ToJsonString(this IHeaderDictionary headers)
    {
        if (headers.Count == 0)
            return "{}";

        // Take the pair out of the cache while a custom header enumerator might reenter.
        (ArrayBufferWriter<byte>? buffer, Utf8JsonWriter? writer) = _cached;
        _cached = default;
        buffer ??= new ArrayBufferWriter<byte>(512);
        writer ??= new Utf8JsonWriter(buffer, new JsonWriterOptions { SkipValidation = true });

        try
        {
            WriteHeaders(headers, writer);
            writer.Flush();
            return Encoding.UTF8.GetString(buffer.WrittenSpan);
        }
        finally
        {
            writer.Reset(buffer);
            buffer.Clear();
            if (buffer.Capacity <= 16 * 1024)
                _cached = (buffer, writer);
            else
                writer.Dispose();
        }
    }

    private static void WriteHeaders(IHeaderDictionary headers, Utf8JsonWriter writer)
    {
        writer.WriteStartObject();

        if (headers.GetType() == typeof(HeaderDictionary))
        {
            var dictionary = (HeaderDictionary)headers;
            foreach ((string key, StringValues values) in dictionary)
                WriteHeader(writer, key, values);
        }
        else
        {
            foreach ((string key, StringValues values) in headers)
                WriteHeader(writer, key, values);
        }

        writer.WriteEndObject();
    }

    private static void WriteHeader(Utf8JsonWriter writer, string key, StringValues values)
    {
        writer.WritePropertyName(key);

        int count = values.Count;

        if (count <= 1)
        {
            // Avoid StringValues.ToString() to prevent join allocations / formatting paths.
            // If count == 0, write empty string (matches StringValues.ToString() behavior)
            writer.WriteStringValue(count == 1 ? values[0] : string.Empty);
            return;
        }

        writer.WriteStartArray();
        for (int i = 0; i < count; i++)
            writer.WriteStringValue(values[i]);
        writer.WriteEndArray();
    }
}
