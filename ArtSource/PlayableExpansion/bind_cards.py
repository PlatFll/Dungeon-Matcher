from pathlib import Path
import json,re,uuid
cards=json.loads(Path('ArtSource/PlayableExpansion/cards.json').read_text(encoding='utf8'))
root=Path('Assets/_Game/Resources/RunUpgrades');catalog=root/'PrototypeRunUpgradeCatalog.asset'
text=catalog.read_text(encoding='utf8'); template=(root/'RunUpgrade_DustCloak.asset').read_text()
for actor,id,title,description,rarity,reference in cards:
    name='RunUpgrade_'+''.join(word.title() for word in id.split('_'))
    path=root/(name+'.asset')
    portrait=Path('Assets/_Game/Resources/UI/UpgradePick/Portraits')/f'CardArt_{id}.png.meta'
    sprite_guid=re.search(r'^guid: (\w+)$',portrait.read_text(),re.M)[1]
    artwork='{fileID: 21300000, guid: '+sprite_guid+', type: 3}'
    content=template.split('  upgradeId:')[0].replace('RunUpgrade_DustCloak',name)
    for field,value in [('upgradeId',id),('displayTitle',title),('description',description),('rarity',rarity),('usesAuthoredAbilityRarity',1),('weight',1),('maxStacks',1),('minimumWave',1),('maximumWave',0),('theme',1),('requiredPlayerId',actor),('requiredAbilityId',actor),('requiredSpecial',0),('requiresEnergyBudget',0),('prerequisiteUpgradeIds',[]),('excludedUpgradeIds',[]),('modifiers',[]),('mechanicGrants',[])]:
        content+='  '+field+': '+json.dumps(value,ensure_ascii=False)+'\n'
    content+='  artwork: '+artwork+'\n';path.write_text(content,encoding='utf8')
    guid=uuid.uuid5(uuid.NAMESPACE_URL,'dungeonmatcher/PlayableExpansion/card/'+id).hex
    meta=(root/'RunUpgrade_DustCloak.asset.meta').read_text();path.with_suffix('.asset.meta').write_text(re.sub(r'guid: \w+','guid: '+guid,meta,count=1))
    if guid not in text:text=text.rstrip()+'\n  - {fileID: 11400000, guid: '+guid+', type: 2}\n'
catalog.write_text(text,encoding='utf8')
