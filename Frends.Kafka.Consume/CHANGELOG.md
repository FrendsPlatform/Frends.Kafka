# Changelog

## [3.1.0] - 2026-12-07
### Important
- Version 3.0.0 has been unlisted from the feed. It changed the Task parameters, but did not include migration data. Use 3.1.0 instead.
- Updating from 2.x to 3.1.0 currently requires manual parameter changes. See "Breaking changes" under 3.0.0 for each change (old name → new name).
- This package includes migration data (`migration.json`). In an upcoming version, Frends will apply these parameter changes automatically when you
  update the Task. Until then the data is not used.
### Changed
- Task now targets .NET 8 and .NET 10.
### Fixed
- Added migration.json to the package with the 3.0.0 migrations.


## [3.0.0] - 2026-10-27 (UNLISTED, use 3.1.0)
> This version is no longer available in the feed. Use 3.1.0, which includes the automatic migration for these changes.
### Changed
- Task now targets .NET 8.
- **[Breaking Change]** Socket, SASL, SSL and Schema Registry parameters are now grouped under a single Connection parameter.
- Result now contains an Error property describing the failure when the Task does not throw.
- Added Options.ThrowErrorOnFailure and Options.ErrorMessageOnFailure to control error handling.

## [2.0.0] - 2024-05-15
### Added
- Support for Confluent Schema Registry based Avro.
- New parameter Options.Debug.
### Changed
- Confluent.Kafka updated from version 1.9.3 to 2.4.
- Input.Partition change: Consume from all topic's partitions if set to -1.
- New parameter: Options.EncodeMessageKey to choose whether this Task will try to encode consumed key to string from byte[]
- Message class change: string Key, string Value replaced by dynamic Key, dynamic Value.
- Result.Messages renamed to Result.Data.
- Removed optional parameters: ApiVersionRequest, ApiVersionFallbackMs, ApiVersionRequestTimeoutMs, AllowAutoCreateTopics, 

## [1.1.0] - 2023-11-27
### Added
- Added a partition as input parameter to the task.

## [1.0.1] - 2023-04-17
### Fixed
- Changed Task to set ssl.SslCaCertificateStores only if it's set as parameter.

## [1.0.0] - 2022-10-19
### Added
- Initial implementation
