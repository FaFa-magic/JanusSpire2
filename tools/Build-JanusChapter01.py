"""Authoring source for the original mod story; run with LoRA's Python environment."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
lines=[]
def add(speaker,zh,ja,expression='normal',effect='',background='',portrait=True,caption=''):
    item=dict(id=f'ch01_{len(lines)+1:03}',speaker=speaker,text={'zhs':zh,'jpn':ja},expression=expression,portrait=portrait)
    if effect:item['effect']=effect
    if background:item['background']=background
    if speaker=='janus':
        item['voice']=item['id']+'.ogg'
        item['caption']=caption or '若い女性の、柔らかく少し内気な声。指揮官に優しく話しかける。自然な会話の調子。'
    lines.append(item)

add('narrator','返航途中，海面忽然安静下来。航向仪上的指针缓缓偏转，明明是白昼，远处却浮起一道没有尽头的暮色。','帰投の途中、海が不意に静まり返った。方位計の針がゆっくりとずれ、昼の水平線に、終わりのない夕闇が浮かび上がる。',background='sea',portrait=False)
add('janus','指挥官……那边的海面，好像折起来了。不是浪……天上的云，也映到了不该出现的地方。','指揮官……あそこの海、折れ曲がっているみたいです。波じゃなくて……雲まで、変なところに映っていて。','surprised',caption='若い女性の柔らかい声。不思議な光景に気づき、戸惑いながら小声で報告する。')
add('commander','停止前进。先向港区发送坐标，保持在我身边。','前進を止めよう。母港へ座標を送って、私のそばを離れないで。')
add('janus','是、是！……没有回应。刚才还能听见的无线电，现在只剩下杂音了……','は、はい！……返事がありません。さっきまで聞こえていた無線が、今は雑音ばかりで……。','worried')
add('narrator','这像镜面海域的异常，却没有足够的证据。还没来得及后退，脚下的海与头顶的天空便同时翻转。雅努斯伸来的手，成为视野中最后一道清晰的轮廓。','鏡面海域にも似ているが、判断するには情報が足りない。後退するより早く、海と空が同時に反転した。差し伸べられたジェーナスの手だけが、最後まで見えていた。',effect='flash',portrait=False)
add('janus','指挥官！请抓住我——！','指揮官！手を、つかんでくださいっ！','surprised','shake',caption='若い女性の高めの声。大切な相手を助けようと切迫して呼びかける。短く、必死に。')
add('narrator','潮声消失了。再次睁开眼时，掌心仍被紧紧握着。背后是冰冷的石壁，脚下潮湿的砖缝里，长着陌生的青苔。','潮騒が消えた。目を開けると、手はまだ強く握られていた。背には冷たい石壁。湿った石畳の隙間から、見知らぬ苔が伸びている。',background='tower',portrait=False)
add('janus','指挥官……？太、太好了……您醒了。有没有哪里疼？请不要勉强站起来……','指揮官……？よ、よかった……目が覚めたんですね。痛いところはありませんか？無理に立たないでください……。','worried')
add('commander','我没事。雅努斯，你有没有受伤？','私は大丈夫。ジェーナスは、けがをしていない？')
add('janus','雅努斯也没事。只是……这里闻不到海的气味，也看不见我们的船。','ジェーナスも大丈夫です。ただ……ここ、海の匂いがしなくて。私たちの船も見当たらないんです。','worried')
add('narrator','高处的拱廊隐没在阴影中，盘绕的根须穿过石柱。我们身后没有海，只有一面严丝合缝的墙。唯一能走的路，是向上的阶梯。','頭上の回廊は影に沈み、木の根が石柱を貫いていた。振り返っても海はなく、隙間のない壁があるだけだ。進めるのは、上へ続く階段だけだった。',portrait=False)
add('commander','先确认这里的情况。还不能断定是塞壬制造的空间，我们得留意所有线索。','まずは周囲を確かめよう。セイレーンの空間だとは、まだ決めつけられない。手がかりを一つずつ探そう。')
add('janus','嗯……紧急联络也没有回应。标记都还在，可是海图上，没有这样的地方……','はい……緊急通信にも返事がありません。印は残っているのに、海図にはこんな場所、載っていなくて……。','worried')
add('narrator','远处传来湿漉漉的拖行声。一团酸绿色的黏液从砖缝间挤出来，摇晃着向我们靠近。','奥から、濡れたものを引きずる音がした。酸のような緑色の塊が石畳の隙間からにじみ出て、こちらへ近づいてくる。',portrait=False)
add('janus','咿……！那、那团东西在动……指挥官，请退后一点！','ひゃっ……！あ、あれ、動いて……指揮官、少し下がってください！','surprised','shake',caption='内気な若い女性の声。思わず驚いた後、指揮官を守ろうと声に力を込める。')
add('commander','别急，它转过来时会停一下。看准空隙，我们从右边过去。','落ち着いて。向きを変える時に、少し止まる。隙を見て右へ抜けよう。')
add('janus','看准空隙……是。没、没关系的，雅努斯……指挥官就在这里。','隙を見て……はい。だ、大丈夫よ、ジェーナス……指揮官が、ここにいてくれるから。','worried',caption='柔らかい少女の声。不安をこらえ、自分自身をそっと励ます。最後は少し落ち着く。')
add('narrator','她的手还在轻轻发抖，脚步却没有后退。短促的火光掠过回廊，黏液缩进暗处，我们趁机退到一处明亮的壁龛旁。','彼女の手はかすかに震えていた。それでも、足は退かなかった。短い閃光が回廊を走る。緑の塊が闇へ縮む間に、私たちは明るい壁龕へ移った。',effect='attack',portrait=True)
add('janus','刚才……没有拖您的后腿吧？雅努斯明明说过，要好好保护指挥官，却连这里是什么地方都不知道……','今の……足手まといに、なりませんでしたか？指揮官を守るって決めたのに、ここがどこなのかも、分からなくて……。','worried')
choice=dict(id='ch01_020',speaker='commander',text={'zhs':'我在她身旁蹲下，让我们的视线落在同样的高度。','jpn':'彼女の隣にかがみ、目の高さを合わせた。'},portrait=True,expression='worried',choices=[{'zhs':'你刚才保护了我。接下来，换我陪着你。','jpn':'さっきは守ってくれた。ここからは、私も一緒だ。'},{'zhs':'害怕也没关系。牵住我的手，我们一起想办法。','jpn':'怖くても大丈夫。手をつないで、一緒に考えよう。'}])
lines.append(choice)
add('janus','……您愿意一直陪着雅努斯吗？那……我想再试着勇敢一点。只有一点点，也可以吗？','……ジェーナスと、ずっと一緒にいてくれますか？それなら……もう少しだけ、勇気を出してみたいです。ほんの少しでも、いいですか？','shy')
add('commander','当然。勇敢不是不害怕。我们可以一边害怕，一边找回家的路。','もちろん。怖くないことだけが勇気じゃない。怖くても、一緒に帰り道を探せばいい。')
add('narrator','她松开攥皱的裙角，小心地把手放回我的掌心。壁龛深处，一张破旧的纸上画着分岔的路线：战斗、营火、商店，和最上方的骷髅。','握りしめていた裾を離し、彼女はそっと私の手を取り直した。壁龕の奥の古い紙には、枝分かれした道が描かれている。戦い、焚き火、店、そして一番上の髑髏。',portrait=False)
add('janus','这些像是……路线图？营火可以休息，袋子的记号，也许是能补充物资的地方……','これって……道案内でしょうか？焚き火なら休めそうですし、袋の印は、物資を補給できる場所かも……。','normal')
add('commander','至少我们有了方向。你看，所有路线都在往上延伸。这里的人，也许知道这座塔的出口在哪里。','少なくとも、進む方向は分かった。どの道も上へ続いている。ここにいる誰かが、塔の出口を知っているかもしれない。')
add('janus','要一直……往上走吗？最高的那个记号，看起来有点可怕……','ずっと……上へ登るんですか？一番上の印、少し怖そうですけど……。','worried')
add('commander','先走到下一个安全的地方就好。寻找出口、联络港区，两件事都继续做。我们一起回去。','まずは、次に休める場所まで。出口を探すことも、母港への通信も、続けよう。二人で帰るんだ。')
add('janus','……是。不能让港区的大家一直担心。贾维斯要是知道了，也一定会来找我们的……所以，我们也要努力才行。','……はい。母港のみんなを、ずっと心配させたくありません。ジャーヴィスちゃんも、きっと探してくれるから……私たちも、頑張らなくちゃ。','normal')
add('narrator','她从随身的物品中取出一本小小的日记。纸页的边角沾了水，幸好还能写字。她在新的一页上，认真画下我们所在的壁龛。','彼女は荷物から、小さな日記帳を取り出した。端は濡れていたが、まだ文字は書ける。新しいページに、今いる壁龕を丁寧に描き込んだ。',portrait=False)
add('janus','雅努斯来记下走过的路吧。遇到的东西、可以休息的地方……还有，指挥官教给我的办法。这样，下次就不会弄错了。','通った道は、ジェーナスが書いておきます。出会ったものや、休める場所……指揮官に教わったことも。そうしたら、次は間違えずに済みますから。','normal')
add('commander','那这就是我们的归航日记。第一条：两个人都平安。','それじゃあ、私たちの帰航日誌だ。最初の一行は、二人とも無事。')
add('janus','两个人……都平安。嗯，这一条，雅努斯会好好记住的。','二人とも……無事。はい。この一行は、ジェーナスが大切に覚えておきます。','smile')
add('narrator','笔尖停了一下，又添上了一行小字。她把本子递过来，耳尖染上了淡淡的红。','ペン先が一度止まり、小さな一行が書き添えられた。彼女は耳をほんのり赤くして、日記帳をこちらに差し出した。',portrait=False)
add('janus','“和指挥官一起，回到港区。”……写在这里，就像约好了，对吗？','「指揮官と一緒に、母港へ帰る」……ここに書いたら、約束みたいに、なりますよね？','shy')
add('commander','嗯，约好了。回去以后，再一起把这段经历写完。','ああ、約束だ。帰ったら、一緒にこの続きを書こう。')
add('janus','那、那个……到时候，能听雅努斯慢慢讲吗？可能会说得有点乱……不过，能和您一起回去的话，一定是个很好的结尾。','あ、あの……帰ったら、ジェーナスの話をゆっくり聞いてくれますか？うまく話せないかも、しれませんけど……二人で帰れたら、きっと素敵な終わりになりますね。','smile')
add('narrator','阶梯深处又响起陌生的声音。雅努斯抬头看了看，没有松开手。我们把路线图收好，朝第一段向上的石阶走去。','階段の奥で、また知らない音がした。ジェーナスは顔を上げ、それでも手を離さなかった。地図をしまい、最初の石段へ足を踏み出す。',portrait=False)
add('janus','走、走吧，指挥官。雅努斯会跟紧您的……要是我又害怕了，就再叫一下我的名字，好吗？','い、行きましょう、指揮官。ジェーナス、ちゃんとついていきますから……また怖くなったら、名前を呼んでくれますか？','shy')
add('commander','好。雅努斯，我们出发。','分かった。ジェーナス、出発しよう。')
add('narrator','这里没有海风，归航也没有航标。但从这一刻起，通往塔顶的路上，有了两个人的脚步声。','ここには潮風も、帰りを導く灯台もない。それでも今、塔の上へ続く道に、二人分の足音が響き始めた。',portrait=False)
add('narrator','第一章 · 完','第一章・完',portrait=False)
lines[-1]['end_chapter'] = True

chapter=dict(id='chapter01',title={'zhs':'第一章 · 海声未至之处','jpn':'第一章・潮騒の届かない場所'},lines=lines)
out=ROOT/'JanusSpire2/story/chapter01.json';out.parent.mkdir(parents=True,exist_ok=True)
translations=json.loads((ROOT/'tools/story/chapter01_translations.json').read_text(encoding='utf-8'))
chapter['title'].update(translations['title'])
previous=json.loads(out.read_text(encoding='utf-8')) if out.exists() else {'lines':[]}
previous={line['id']:line for line in previous['lines']}
for line in lines:
    translated=translations['lines'][line['id']]
    for language in ['eng','kor']:line['text'][language]=translated[language]
    for option,extra in zip(line.get('choices',[]),translated.get('choices',[])):
        option.update(extra)
    old=previous.get(line['id'],{})
    if old.get('text',{}).get('jpn')==line['text']['jpn'] and 'voice_seconds' in old:
        line['voice_seconds']=old['voice_seconds']
out.write_text(json.dumps(chapter,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(f'{len(lines)} entries, {sum("voice" in l for l in lines)} voiced Janus lines: {out}')
