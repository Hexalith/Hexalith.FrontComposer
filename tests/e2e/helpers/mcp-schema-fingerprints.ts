import { existsSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const sourceToolsAlgorithm = 'frontcomposer.schema.sha256.v1.sourcetools-blob';
const repoRoot = resolve(fileURLToPath(new URL('../../..', import.meta.url)));
const generatedManifestRelativePaths = [
  'samples/Counter/Counter.Domain/obj/Release/net11.0/generated/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.FrontComposerGenerator/FrontComposerMcpManifest.g.cs',
  'samples/Counter/Counter.Domain/obj/Debug/net11.0/generated/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.FrontComposerGenerator/FrontComposerMcpManifest.g.cs',
  'samples/Counter/Counter.Specimens.Domain/obj/Release/net11.0/generated/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.FrontComposerGenerator/FrontComposerMcpManifest.g.cs',
  'samples/Counter/Counter.Specimens.Domain/obj/Debug/net11.0/generated/Hexalith.FrontComposer.SourceTools/Hexalith.FrontComposer.SourceTools.FrontComposerGenerator/FrontComposerMcpManifest.g.cs',
];

export const staleSourceToolsFingerprintHeader = `${sourceToolsAlgorithm}:${'0'.repeat(64)}`;

// Undefined means the manifest does not declare the command. Null means the matching command lacks a valid fingerprint.
export const findGeneratedCommandFingerprint = (source: string, descriptorName: string): string | null | undefined => {
  const nameArgument = `ProtocolName: ${JSON.stringify(descriptorName)},`;
  const descriptors = source.split(/^[ \t]*new Mcp(?:Command|Resource)Descriptor\(\r?$/mu).slice(1);
  const descriptor = descriptors.find((block) => block.trimStart().startsWith(nameArgument));
  if (descriptor === undefined) {
    return undefined;
  }

  const fingerprint = /^[ \t]*Fingerprint: new SchemaFingerprint\(AlgorithmId: "([^"\r\n]+)", Value: "([a-f0-9]{64})",[^\r\n]*\)\),\r?$/mu.exec(descriptor);
  return fingerprint ? `${fingerprint[1]}:${fingerprint[2]}` : null;
};

export const getGeneratedSchemaFingerprintHeader = (descriptorName: string): string => {
  for (const relativePath of generatedManifestRelativePaths) {
    const manifestPath = resolve(repoRoot, relativePath);
    if (!existsSync(manifestPath)) {
      continue;
    }

    const fingerprint = findGeneratedCommandFingerprint(readFileSync(manifestPath, 'utf8'), descriptorName);
    if (fingerprint === null) {
      throw new Error(`Descriptor ${descriptorName} in ${relativePath} does not declare a schema fingerprint.`);
    }
    if (fingerprint !== undefined) {
      return fingerprint;
    }
  }

  throw new Error(
    `Generated MCP descriptor ${descriptorName} was not found. Build samples/Counter/Counter.Web before running MCP schema E2E tests.`,
  );
};
