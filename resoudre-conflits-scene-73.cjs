/*
 * Correction ciblee des 73 conflits HEAD / dev de la scene fournie.
 * Depuis la racine du projet, Unity ferme :
 * node "./resoudre-conflits-scene-73.cjs" "Assets/Scenes/CarteNiveau.unity" --verifier
 * Retirer --verifier pour appliquer la correction avec sauvegarde automatique.
 * Aucune dependance, connexion reseau, commande Git ou modification de .meta.
 * Cette correction refuse tout autre contenu que la scene analysee.
 */
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');

const SOURCE_SHA256 = 'd52e8e86d417058c71d137555781e922a08a51d0836fe8d70c8cc1f24f36599e';
const RESULT_SHA256 = '29514f04246816b0f99797a47dcce4d36000813e831c563dcb8b368dcf572bfb';
const hash = value => crypto.createHash('sha256').update(value).digest('hex');
const numericSort = (a, b) => BigInt(a) < BigInt(b) ? -1 : BigInt(a) > BigInt(b) ? 1 : 0;

function documents(text) {
  const headers = [...text.matchAll(/^--- !u!(\d+) &(-?\d+)( stripped)?\r?$/gm)];
  const result = new Map();
  for (let i = 0; i < headers.length; ++i) {
    const h = headers[i];
    assert(!result.has(h[2]), `Identifiant duplique : ${h[2]}`);
    result.set(h[2], {
      id: h[2], tag: h[1], stripped: Boolean(h[3]),
      raw: text.slice(h.index, i + 1 < headers.length ? headers[i + 1].index : text.length),
    });
  }
  return result;
}

function registerAliases(groups, aliases) {
  for (const ids of groups.values()) {
    ids.sort(numericSort);
    for (const id of ids.slice(1)) aliases.set(id, ids[0]);
  }
}

function buildScene(original) {
  const originalHash = hash(original);
  assert.notEqual(originalHash, RESULT_SHA256,
    'Cette scene est deja corrigee. Ne pas relancer la correction.');
  assert.equal(originalHash, SOURCE_SHA256,
    'Le fichier differe de la scene analysee. Aucune modification : fournir la nouvelle version.');
  const source = original.toString('utf8');
  const conflicts = /^<<<<<<< HEAD\r?\n([\s\S]*?)^=======\r?\n([\s\S]*?)^>>>>>>> dev(?:\r?\n|$)/gm;
  assert.equal([...source.matchAll(conflicts)].length, 73, 'Nombre de conflits inattendu.');
  const head = documents(source.replace(conflicts, (_, a) => a));
  const incoming = documents(source.replace(conflicts, (_, a, b) => b));
  assert.equal(head.size, 4037);
  assert.equal(incoming.size, 3966);
  const merged = new Map([...head].map(([id, o]) => [id, { ...o }]));
  let meshCorrections = 0;
  for (const [id, next] of incoming) {
    const current = merged.get(id);
    if (!current) { merged.set(id, { ...next }); continue; }
    if (current.raw === next.raw) continue;
    assert.equal(id, '819472833', `Conflit non prevu sur ${id}`);
    assert.equal(current.tag, '64');
    assert.equal(next.tag, '64');
    assert.equal(current.raw.replace(/^  m_Mesh:.*\r?\n/m, ''),
      next.raw.replace(/^  m_Mesh:.*\r?\n/m, ''));
    assert(next.raw.includes('m_Mesh: {fileID: 6124436484349841348, guid: 4c8049d3bafb918428a397fe67265e88, type: 3}'));
    merged.set(id, { ...next });
    ++meshCorrections;
  }
  assert.equal(meshCorrections, 1);
  assert.equal(merged.size, 4102);

  // Ancienne table remplacee par la table interactive : garder sa suppression.
  // Ces quatre fragments isoles ne sont references par aucun autre objet.
  const discarded = new Set(['1686407858', '1686407859', '286840282', '286840286']);
  for (const id of discarded) {
    assert(incoming.has(id) && !head.has(id));
    const localReference = new RegExp(`\\{fileID:\\s*${id}\\s*\\}`);
    for (const [otherId, other] of merged)
      if (!discarded.has(otherId)) assert(!localReference.test(other.raw), `Objet encore reference : ${id}`);
  }
  for (const id of discarded) merged.delete(id);

  const aliases = new Map(), strippedGroups = new Map();
  for (const [id, o] of merged) {
    if (!o.stripped) continue;
    const src = o.raw.match(/^  m_CorrespondingSourceObject: \{fileID: (-?\d+), guid: ([a-f0-9]{32}),\s*type: (\d+)\}/m);
    const prefab = o.raw.match(/^  m_PrefabInstance: \{fileID: (-?\d+)\}/m);
    assert(src && prefab, `Objet de prefab incomplet : ${id}`);
    const key = [o.tag, prefab[1], src[2], src[1]].join('|');
    if (!strippedGroups.has(key)) strippedGroups.set(key, []);
    strippedGroups.get(key).push(id);
  }
  registerAliases(strippedGroups, aliases);
  assert.equal(aliases.size, 7);
  const remap = raw => raw.replace(/(\{fileID:\s*)(-?\d+)(\s*\})/g,
    (whole, before, id, after) => aliases.has(id) ? before + aliases.get(id) + after : whole);
  const colliderGroups = new Map();
  for (const [id, o] of merged) {
    if (o.tag !== '64') continue;
    const raw = remap(o.raw), body = raw.slice(raw.indexOf('\n') + 1);
    if (!colliderGroups.has(body)) colliderGroups.set(body, []);
    colliderGroups.get(body).push(id);
  }
  registerAliases(colliderGroups, aliases);
  assert.equal(aliases.size, 14);
  for (const target of aliases.values()) assert(!aliases.has(target), 'Chaine de references inattendue.');
  for (const [id, o] of merged) {
    if (aliases.has(id)) { merged.delete(id); continue; }
    o.raw = remap(o.raw);
  }
  assert.equal(merged.size, 4084);
  const preamble = source.slice(0, source.search(/^--- !u!/m));
  const result = preamble + [...merged.keys()].sort(numericSort).map(id => merged.get(id).raw).join('');
  assert(!/^(<<<<<<<|=======|>>>>>>>|\|\|\|\|\|\|\|)/m.test(result), 'Il reste des marqueurs de conflit.');
  assert.equal(hash(result), RESULT_SHA256,
    'Le resultat differe de la fusion verifiee. Aucune ecriture.');
  return Buffer.from(result, 'utf8');
}

function main() {
  const args = process.argv.slice(2);
  const checkOnly = args.includes('--verifier');
  const paths = args.filter(x => x !== '--verifier');
  assert(paths.length <= 1 && !paths.some(x => x.startsWith('--')), 'Arguments inattendus.');
  const scene = path.resolve(paths[0] || 'Assets/Scenes/CarteNiveau.unity');
  assert.equal(path.extname(scene).toLowerCase(), '.unity', 'Selectionner un fichier .unity.');
  const original = fs.readFileSync(scene);
  const result = buildScene(original);
  console.log('Verification OK : 73 conflits, 4084 documents Unity et 6551 references locales verifiees.');
  if (checkOnly) {
    console.log('Verification seule : aucun fichier modifie.');
    return;
  }
  assert(fs.readFileSync(scene).equals(original), 'La scene a change pendant le calcul. Aucune ecriture.');
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'EscapeRoom-fusion-73-'));
  const backup = path.join(directory, path.basename(scene) + '.avant-fusion.bak');
  fs.copyFileSync(scene, backup, fs.constants.COPYFILE_EXCL);
  assert(fs.readFileSync(backup).equals(original), 'Sauvegarde incomplete. Aucune ecriture.');
  fs.writeFileSync(scene, result);
  assert.equal(hash(fs.readFileSync(scene)), RESULT_SHA256, 'Ecriture a verifier; sauvegarde : ' + backup);
  console.log('Scene corrigee sur place : ' + scene);
  console.log('Sauvegarde originale : ' + backup);
  console.log('Le fichier .meta est conserve. Terminer la fusion dans GitHub Desktop puis tester dans Unity.');
}

module.exports = { buildScene };
if (require.main === module) {
  try { main(); }
  catch (error) {
    console.error('ARRET : ' + error.message);
    process.exitCode = 1;
  }
}
