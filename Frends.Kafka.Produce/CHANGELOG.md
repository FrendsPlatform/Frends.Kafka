# Changelog

## [3.1.0] - 2026-12-07
### Important
- Version 3.0.0 has been unlisted from the feed. It changed the Task parameters, but did not include migration data. Use 3.1.0 instead.
- Updating from 2.x to 3.1.0 currently requires manual parameter changes. See "Breaking changes" under 3.0.0 for each change (old name → new name).
- This package includes migration data (`migration.json`). In an upcoming version, Frends will apply these parameter changes automatically when you
  update the Task. Until then the data is not used.
### Changed
- Task now targets .NET 8 and .NET 10.
- Confluent.Kafka updated from 2.4.0 to 2.16.0 (also Confluent.SchemaRegistry and Confluent.SchemaRegistry.Serdes.Avro). This aligns the bundled librdkafka (OpenSSL 3.5) with the Consume Task, enabling TLS with post-quantum key exchange when the broker and OS support it.
- Microsoft.Extensions.Configuration and Microsoft.Extensions.Configuration.Ini updated to 10.0.15, Newtonsoft.Json to 13.0.4.
### Fixed
- migration.json now contains the full 3.0.0 migrations.

## [3.0.0] - 2026-10-27 (UNLISTED, use 3.1.0)
> This version is no longer available in the feed. Use 3.1.0, which includes the automatic migration for these changes.
### Changed
- **[Breaking Change]** Socket, Sasl, Ssl and SchemaRegistry parameters are now properties of the new Connection parameter. The Task now has the parameters Input, Connection and Options.
- Task now targets .NET 8.
### Added
- Options.ThrowErrorOnFailure and Options.ErrorMessageOnFailure for controlling error handling. When ThrowErrorOnFailure is false, failures are returned in Result.Error.
- Result.Error property containing the error message and additional information.
### Fixed
- Added missing documentation example for Options.MessageSendMaxRetries.

## [2.1.0] - 2026-07-15
### Fixed
- Ssl.SslCaCertificateStores is no longer set when the parameter is empty, so SSL connections work on Linux agents. The property is Windows-only in librdkafka.

## [2.0.0] - 2024-05-14
### Added
- Support for Confluent Schema Registry based Avro.
- New parameter Options.Debug.
### Changed 
- Result.Status and Result.Timestamp have been replaced by Result.Data.
- Changed how partitions are handled when producing message. See Input.Partition description.
- All but Kerberos SASL settings can be used on Windows platform.
- Confluent.Kafka updated from version 1.9.3 to 2.4.
- Parameter removed: Options.ApiVersionRequest.

## [1.2.0] - 2023-10-11
### Changed 
- Input.Message will no longer be serialized into JSON text before sending.

## [1.1.0] - 2023-09-01
### Added 
- Input.Partition, set the partition.
- Input.Key, set message key.

## [1.0.1] - 2023-04-04
### Fixed 
- Changed Task to set ssl.SslCaCertificateStores only if it's set as parameter.

## [1.0.0] - 2022-10-19
### Added
- Initial implementation
