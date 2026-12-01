"""Original Chapter 2, authored in four languages; speech is Japanese only."""
import json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
lines=[]
scene='battle'
STYLES={
 'gentle':'柔らかい若い女性の声。指揮官に丁寧に話す。控えめで温かい、自然な会話。',
 'shy':'内気な若い女性。照れて声を小さくし、少しためらう。冒頭の息混じりの声を短く自然に。叫ばない。',
 'uneasy':'不安そうな柔らかい若い女性の声。冒頭のうぅは息混じりに細く伸ばす。その後は丁寧な会話。',
 'surprised':'予想外の言葉に短く驚く若い女性。冒頭のえっを短く、その後は照れた小声。大声で叫ばない。',
 'startled':'物音にびくっとする若い女性。冒頭のひゃあっは一瞬高く跳ね、その後は息を整え、小声に戻る。',
 'battle':'内気でも大切な指揮官を守ろうとする若い女性。緊張しながらも最後まで明瞭に、決意を込めて。',
 'maid':'メイドの仕事を思い出し、丁寧に給仕しようとする若い女性。少し不慣れで照れながら、優しく話す。',
 'sleepy':'疲れて眠りかけた若い女性。小さな息声で、ゆっくり途切れがちに。落ち着いて優しく、苦しそうにしない。'
}
def add(speaker,zh,ja,en,ko,expression='normal',style='gentle',**extra):
    line=dict(id=f'ch02_{len(lines)+1:03}',speaker=speaker,text=dict(zhs=zh,jpn=ja,eng=en,kor=ko),expression=expression,scene=scene)
    if speaker=='janus':
        line.update(voice=line['id']+'.ogg',caption=STYLES[style],voice_style=style)
        if style in ('shy','uneasy','maid','sleepy'):line['voice_reference']='maid_login'
    line.update(extra);lines.append(line)
def n(*args,**kw):add('narrator',*args,**kw)
def c(*args,**kw):add('commander',*args,**kw)
def j(*args,**kw):add('janus',*args,**kw)

n('离开最初的石廊后，我们走过了许多岔路。日记里添了地图、敌人的习性，还有越来越多的卡牌。如今，二层的知识恶魔挡在前方。','最初の回廊を出てから、幾つもの分かれ道を越えてきた。日記には地図や敵の特徴、そして新たなカードが増えた。今、第二層の知識の悪魔が立ちはだかっている。','Since leaving that first passage, we had crossed many branching paths. Maps, enemy habits and new cards filled the diary. Now the Knowledge Demon of the second act stood before us.','첫 회랑을 떠난 뒤 여러 갈림길을 지났다. 일기에는 지도와 적의 습성, 새로운 카드들이 늘었다. 이제 2막의 지식의 악마가 앞을 가로막고 있었다.',portrait=False,opponent='idle',props=[])
n('三次攻击接连撞上防护。雅努斯稳住身体，手中的卡牌没有散落。恶魔身上的黑猫之印尚未消散，下一轮「思考」的意图已经浮现。','三度の攻撃が防壁にぶつかった。ジェーナスは踏みとどまり、カードを握り直す。悪魔には黒猫の印が残り、次の「熟考」の予兆が見えていた。','Three blows crashed against our defenses. Janus steadied herself without dropping a card. Black Cat Seals still marked the demon; its next intent was to Ponder.','세 번의 공격이 방어를 두드렸다. 제너스는 카드를 놓치지 않고 몸을 지탱했다. 악마에게는 검은 고양이의 인장이 남아 있었고, 다음 「사색」의 의도가 드러났다.',effect='shake',opponent='idle')
j('它又要恢复了吗……？指挥官，雅努斯还能继续！','また回復するんですか……？指揮官、ジェーナス、まだやれます！',"It's going to heal again...? Commander, I can keep going!",'또 회복하려는 건가요……? 지휘관님, 제너스는 아직 할 수 있어요!','worried','battle')
c('看着手里的牌。先用「花前月下」，把「约会」收进日记，换一张。','手札を見て。「花鳥風月」で「デート」を日記へ。まず一枚、引き直そう。','Look at your hand. Use Moon and Flowers to put Date in the diary and draw another card.','손패를 봐. 「꽃과 달」로 「데이트」를 일기에 넣고 한 장 더 뽑자.',props=['MoonAndFlowers','Date'])
j('好、好的。那一张……请不要弄丢了。','は、はい。そのカードは……なくさないでくださいね。',"Y-yes. That card... please don't lose it.",'네, 네. 그 카드는…… 잃어버리지 말아 주세요.','shy','shy')
n('新牌落入手中——「小恶魔」。我指向另一张牌，雅努斯点了点头。','引いたカードは「小悪魔」。別の一枚を指すと、ジェーナスがうなずいた。','The next card was Little Devil. I pointed to another card, and Janus nodded.','새로 뽑은 카드는 「꼬마 악마」였다. 내가 다른 카드를 가리키자 제너스가 고개를 끄덕였다.',props=['CatCatGathering','CatSticker'])
c('「猫猫聚集」。贴纸都给它，然后用「小恶魔」，接上日记里的积累。','「にゃんこ大集合」だ。ステッカーは全部あいつへ。その後に「小悪魔」で、日記の蓄えをつなげよう。','Kitty Gathering. Use all the stickers on it, then Little Devil. Bring everything in the diary together.','「고양이 집회」이야. 스티커를 모두 쓰고 「꼬마 악마」로 일기에 쌓아 둔 힘을 이어 가자.',props=['CatSticker','LittleDevil'])
j('嗯……记下来的事情，也能在这里帮上忙。','はい……書き留めたことも、ここで役に立つんですね。',"Yes... Everything we wrote down can help us here, too.",'네…… 적어 둔 것들도 여기서 도움이 되는군요.','normal','battle')
n('贴纸依次命中，新的黑色印记叠上旧痕。恶魔的手还没有落下。','ステッカーが次々と命中し、黒い印が重なった。悪魔の手は、まだ振り下ろされていない。',"The stickers struck in succession. New black marks layered over the old. The demon's hand had not yet fallen.",'스티커가 연달아 명중하며 검은 인장이 겹쳐졌다. 악마의 손은 아직 내려오지 않았다.',opponent='hurt',props=['LittleDevil','Opportunity'])
c('就是现在——「时机」！','今だ――「好機」！','Now—Opportunity!','지금이야, 「기회」!',props=['Opportunity'])
j('请您……别再靠近指挥官了！','もう……指揮官に近づかないでくださいっ！',"Please... stay away from the Commander!",'이제…… 지휘관님께 다가오지 마세요!','normal','battle',effect='attack')
n('黑猫之印骤然绽放。庞大的身影倾倒，那次即将到来的治疗，也没有了完成的机会。','黒猫の印が一斉に弾けた。巨体が崩れ落ち、迫っていた回復も行われることはなかった。',"The Black Cat Seals burst. The huge figure collapsed before it could complete its next heal.",'검은 고양이의 인장이 일제히 터졌다. 거대한 몸이 무너졌고, 다음 회복은 이루어지지 못했다.',effect='flash',opponent='defeated',props=[])
j('结束……了吗？','終わった……んですか？','Is it... over?','끝난…… 건가요?','worried','gentle')
c('结束了。我们赢了。','終わったよ。私たちの勝ちだ。',"It's over. We won.",'끝났어. 우리가 이겼어.')
j('……太好了。等到了安全的地方，雅努斯有一件事情……想和您说。','……よかった。安全な場所に着いたら、ジェーナス、お話ししたいことが……あるんです。',"...Thank goodness. Once we're somewhere safe, there's something... I'd like to tell you.",'……다행이에요. 안전한 곳에 도착하면, 제너스가 드리고 싶은 말이…… 있어요.','smile','shy')

scene='rest'
n('又走过一段路，我们终于找到下一处营火。石壁遮风，旧木可供歇脚，砧台上留着敲击的痕迹。雅努斯先取出的，仍是日记。','さらに道を進み、次の焚き火にたどり着いた。石壁が風を遮り、古い丸太と金床が置かれている。ジェーナスが最初に取り出したのは、やはり日記だった。','Farther up the path, we found the next campfire. Stone sheltered us from the wind; old logs offered seats beside a scarred anvil. Janus took out her diary first.','조금 더 길을 오른 뒤 다음 모닥불에 도착했다. 돌벽이 바람을 막고, 낡은 통나무와 망치 자국이 남은 모루가 놓여 있었다. 제너스가 먼저 꺼낸 것은 역시 일기였다.',portrait=False,opponent='none',props=['Diary'])
j('最后那一轮，雅努斯想再记一下……下次不一定抽到同样的牌，不能只记住顺序。','最後のターン、もう一度書いておきたいです……次も同じ手札とは限りませんから、順番だけ覚えるのは、だめですよね。',"I'd like to write down that last turn... We may not draw the same hand next time. I shouldn't just memorize the order.",'마지막 턴을 다시 적어 두고 싶어요…… 다음에도 같은 패가 나오는 건 아니니까, 순서만 외우면 안 되겠죠.','normal','gentle')
c('那就只复盘一件事。刚才最关键的是什么？','では一つだけ。さっき、一番大事だったことは？',"Then let's review one thing. What mattered most?",'그럼 하나만 돌아보자. 아까 가장 중요했던 건 뭐였지?')
j('没有急着把「时机」打出去……？听见指挥官的声音，就能把注意力放回来了。','「好機」を急いで使わなかったこと……？指揮官の声を聞くと、ちゃんと目の前に集中できるんです。',"Not rushing to play Opportunity...? Hearing your voice helps me focus again.",'「기회」를 서둘러 쓰지 않은 것……? 지휘관님의 목소리를 들으면 다시 집중할 수 있어요.','normal','gentle')
n('她在旁边画下三只猫，第三只的耳朵有些歪。低头时，裙边一道被石角勾开的线头也露了出来。','三匹の猫を描き足す。三匹目の耳が少し曲がっていた。うつむいた拍子に、石に引っかけた裾のほつれも見えた。',"She drew three cats beside the notes. The third had a crooked ear. As she bent over, I noticed a loose thread where her hem had caught on stone.",'그녀는 옆에 고양이 세 마리를 그렸다. 세 번째 고양이의 귀는 조금 비뚤었다. 고개를 숙이자 돌에 걸려 풀린 치맛단의 실밥도 보였다.',props=['Diary'])
j('那个……衣服沾了灰，裙边也有一点破。雅努斯带着备用的那套，可以稍微……换一下吗？','あの……服に灰がついて、裾も少しほつれてしまって。替えの服を持っているので、少しだけ……着替えてもいいですか？',"Um... My clothes are dusty, and the hem is torn. I brought a spare outfit. May I... change for a moment?",'저기…… 옷에 먼지가 묻고 치맛단도 조금 풀렸어요. 여벌 옷이 있으니 잠깐…… 갈아입어도 될까요?','shy','shy')
c('我在这里看着入口。你到石柱后面去，我不会回头。','入口は私が見ている。柱の向こうを使って。振り返らないよ。',"I'll watch the entrance. Go behind that pillar; I won't turn around.",'내가 입구를 보고 있을게. 기둥 뒤에서 갈아입어. 돌아보지 않을게.')
scene='changing'
n('她拿起小包，绕到了石柱与披风遮住的角落。布料轻响了一阵，随后传来很小的一声叹息。','小さな包みを持ち、柱と外套で隠れた一角へ向かう。衣擦れが続き、小さなため息が聞こえた。','She took a small bundle behind the pillar and the hanging cloak. Fabric rustled, followed by a tiny sigh.','그녀는 작은 꾸러미를 들고 기둥과 외투에 가려진 구석으로 갔다. 옷감이 스치는 소리 뒤로 작은 한숨이 들렸다.',portrait=False,props=[])
j('没关系的，雅努斯……只是换好衣服，再把围裙系好。和港区那次一样……','大丈夫よ、ジェーナス……着替えて、エプロンを結ぶだけ。母港でやった時と、同じだから……。',"It's all right, Janus... Just get changed and tie the apron. Like that day back at port...",'괜찮아, 제너스…… 옷을 갈아입고 앞치마만 매면 돼. 모항에서 했을 때처럼……','worried','uneasy',portrait=False)
j('指、指挥官，还在那边吗？看不见您……有一点不习惯。','し、指揮官、まだそこにいますか？姿が見えないと……少し、落ち着かなくて。',"C-Commander, are you still there? Not being able to see you... makes me a little uneasy.",'지, 지휘관님, 아직 거기 계시죠? 모습이 안 보이니까…… 조금 불안해서요.','worried','uneasy',portrait=False)
c('在。我等你叫我，再回头。','いるよ。呼んでくれるまで、ここで待っている。',"I'm here. I'll wait until you call me.",'여기 있어. 네가 불러 줄 때까지 기다릴게.',portrait=False)
scene='maid'
n('她终于从石柱后走出来。黑白相间的女仆裙换下了沾灰的衣装，发间的小饰物被认真扶正，提灯也被放在了手边。','やがて柱の陰から出てきた。灰まみれの服は白黒のメイド服に替わり、髪飾りも丁寧に整えられている。小さなランタンを手元に置いた。','At last she emerged in a black-and-white maid outfit, her hair ornament carefully straightened. She set a small lantern within reach.','이윽고 그녀가 기둥 뒤에서 나왔다. 먼지 묻은 옷 대신 흑백의 메이드복을 입고, 머리 장식도 단정히 고쳐 쓴 채였다. 손이 닿는 곳에 작은 등불을 내려놓았다.',props=['Lantern'])
j('这套是女仆体验的时候穿过的……那时候大家帮了雅努斯很多忙。现在，也想试着照顾一下指挥官。','これは、メイドのお仕事を体験した時の服です……あの時は、みんなに助けてもらってばかりで。今度は、ジェーナスも指揮官のお世話をしてみたいんです。',"I wore this for the maid experience day... Everyone helped me so much then. Now I'd like to try looking after you, Commander.",'메이드 체험 때 입었던 옷이에요…… 그때는 모두에게 도움을 많이 받았으니까요. 이번에는 제너스도 지휘관님을 돌봐 드리고 싶어요.','shy','maid')
c('很适合你。不过脚疼的话，服务也可以坐着进行。','よく似合うよ。足が痛むなら、座ってお世話してくれていい。',"It suits you. But if your feet hurt, you can look after me sitting down.",'잘 어울려. 발이 아프면 앉아서 해 줘도 괜찮아.')
j('欸……您、您看出来了？只是磨疼一点，锻造的话，雅努斯可以坐着等……','えっ……き、気づいていたんですか？少し擦れただけです。鍛冶をするなら、座って待っていますから……。',"Eh...? Y-you noticed? It's only a little sore. If you're going to smith, I can sit and wait...",'네…… 아, 알고 계셨나요? 조금 쓸렸을 뿐이에요. 제련하실 거라면 앉아서 기다릴 수 있어요……','surprised','surprised')
c('今天选休息。可以准备一杯茶，陪我喝吗？','今日は休もう。お茶を用意して、一緒に飲んでくれる？',"We'll rest today. Could you make some tea and drink it with me?",'오늘은 쉬자. 차를 준비해서 나랑 같이 마셔 줄래?')
j('茶……倒是有的。雅努斯来准备，主人——呜……还是叫指挥官，好不好……？','お茶なら……あります。ジェーナスがご用意します、ご主人さ……うぅ……やっぱり、指揮官って呼んでもいいですか……？',"I do have some tea... I'll prepare it, Mas—ooh... May I just call you Commander...?",'차는…… 있어요. 제너스가 준비할게요, 주인…… 우으…… 역시 지휘관님이라고 불러도 될까요……?','shy','maid')
c('当然。复盘结束，接下来算约会时间。','もちろん。振り返りは終わり。ここからはデートの時間だ。',"Of course. The review is over. From now on, it's our date.",'물론이지. 복기는 끝났어. 이제부터는 데이트 시간이야.')
j('欸、欸……？约会……在这里吗？那、那请您……稍等一下。','え、えっ……？デート……ここで、ですか？そ、それなら……少しだけ、お待ちください。',"E-eh...? A date... here? Th-then... please wait just a moment.",'네, 네에……? 데이트를…… 여기서요? 그, 그럼…… 잠시만 기다려 주세요.','surprised','surprised')

scene='tea'
n('她取出用手帕裹好的茶包，还有一只釉色不匀的小杯子。摆好以后，又悄悄把杯子有斑点的那面转向自己。','ハンカチに包んだ茶葉と、釉薬のむらがある小さなカップを取り出した。並べた後、斑点のある面をそっと自分へ向けた。','She unpacked tea wrapped in a handkerchief and a small, unevenly glazed cup. After setting it down, she quietly turned its spotted side toward herself.','그녀는 손수건에 싼 찻잎과 유약이 고르지 않은 작은 잔을 꺼냈다. 내려놓은 뒤 얼룩진 면을 슬쩍 자기 쪽으로 돌렸다.',props=['TeaCup'])
c('什么时候准备的？','いつ用意したの？','When did you prepare these?','언제 준비한 거야?')
j('路上偶然得到的……有人送了雅努斯茶叶，还给了这个杯子。没有花金币，留着的钱，之后还可以补充药水。','道中、偶然いただいたんです……茶葉と、このカップも。金貨は使っていません。残しておけば、あとでポーションを補充できますから。',"I happened to receive them on the way... Someone gave me the tea and this cup. I didn't spend any gold. We can save it for potions later.",'오는 길에 우연히 받았어요…… 찻잎과 이 잔도요. 골드는 쓰지 않았어요. 남겨 두면 나중에 포션을 보충할 수 있으니까요.','normal','gentle')
c('我没有在查你的账。','会計の確認をしているわけじゃないよ。',"I wasn't checking your accounts.",'장부를 검사하는 건 아니야.')
j('嗯……雅努斯知道。只是想，让您稍微安心一点。','はい……分かっています。ただ、少しでも安心していただきたくて。',"Yes... I know. I just wanted to put your mind at ease.",'네…… 알고 있어요. 조금이라도 안심하셨으면 해서요.','shy','gentle')
n('她小心拆开纸包，将写着字的折角压在下面。热气升起，淡淡的茶香混进了木头燃烧的味道。','紙包みを開き、文字のある折り返しを下へ押さえた。湯気が上がり、ほのかな茶の香りが薪の匂いに混じる。','She opened the packet and tucked its written flap underneath. Steam rose, mingling the faint scent of tea with burning wood.','그녀는 종이 꾸러미를 열고 글씨가 적힌 접힌 부분을 밑으로 눌렀다. 김이 오르며 은은한 차 향이 장작 냄새와 섞였다.',props=['TeaCup','Biscuit'])
j('请用茶……啊，小心烫！这次没有茶托，点心也只剩两块饼干……和港区的下午茶比起来，差得有一点多。','お茶をどうぞ……あっ、熱いのでお気をつけて！受け皿もなくて、お菓子もビスケットが二枚だけ……母港のお茶会とは、少し違いますね。',"Your tea... Ah, careful, it's hot! We have no saucers and only two biscuits... It's rather different from afternoon tea back at port.",'차 드세요…… 아, 뜨거우니 조심하세요! 받침도 없고 과자도 비스킷 두 개뿐이라…… 모항의 티타임과는 조금 다르네요.','normal','maid')
c('这样呢？','こうしたら？','How about this?','이렇게 하면?')
n('我将干净的布折好，垫在杯下。她望着临时的桌布，眼睛弯了一点。我尝了一小口，便把热茶放在旁边慢慢凉着。','清潔な布を畳んでカップの下へ敷いた。即席のクロスを見て、彼女の目が少し和らぐ。私は一口だけ飲み、冷ますために脇へ置いた。','I folded a clean cloth beneath the cups. Her eyes softened at the makeshift tablecloth. I tasted a small sip, then set my hot tea aside to cool.','깨끗한 천을 접어 잔 밑에 깔았다. 임시 식탁보를 본 그녀의 눈매가 부드러워졌다. 나는 한 모금만 맛본 뒤 뜨거운 차를 옆에 두어 식혔다.',props=['TeaSet','Biscuit'])
j('……好像真的有一点茶会的样子了。指挥官，小心烫——','……本当に、少しお茶会らしくなりましたね。指揮官、熱いので――。',"...It really does feel a little like a tea party now. Commander, careful—",'……정말 티타임 같은 느낌이 나네요. 지휘관님, 뜨거우니까――','smile','maid')
c('听见了，正在执行。','了解、ただいま実行中。',"Heard and obeyed.",'들었어. 지금 실행 중이야.')
n('她抿住嘴，努力把笑意藏回去，又低头吹了吹自己的茶。完整的那块饼干被推到我面前，碎边的那块留给了自己。','口元を押さえて笑いを隠し、自分のお茶をそっと吹いた。形の整ったビスケットを私へ寄せ、欠けた方は自分に残している。','She tried to hide a smile and blew softly on her tea. The whole biscuit slid toward me; she kept the chipped one for herself.','그녀는 웃음을 감추려 입을 다물고 자기 차를 살짝 불었다. 온전한 비스킷은 내 앞으로, 가장자리가 부서진 것은 자기 앞으로 놓았다.',props=['Biscuit'])
c('一起吃。放在一起，就看不出哪块碎了。','一緒に食べよう。並べておけば、どちらが欠けたか分からない。',"Let's share. Put them together and you can't tell which one broke.",'같이 먹자. 함께 놓으면 어느 쪽이 부서졌는지 모르잖아.')
j('……指挥官偶尔，也会用一点狡猾的办法呢。啊，雅努斯没有责怪您的意思！','……指揮官って、時々ちょっとずるいですね。あっ、責めているわけでは、ないんです！',"...Sometimes you're a little sneaky, Commander. Ah, I didn't mean that as a complaint!",'……지휘관님도 가끔은 조금 얄미운 방법을 쓰시네요. 아, 탓하는 뜻은 아니에요!','shy','surprised')

scene='quiet'
n('我们并肩坐到背风处。她认真铺平围裙，却发现我的手仍搭在牌组边缘。','風の当たらない所へ並んで座った。彼女はエプロンを丁寧に整え、私の手がまだデッキに触れていることに気づく。',"We sat side by side out of the wind. She carefully smoothed her apron, then noticed my hand still resting on the deck.",'바람이 들지 않는 곳에 나란히 앉았다. 그녀는 앞치마를 단정히 펴다가 내 손이 아직 덱 위에 놓여 있는 것을 알아챘다.',props=['Diary','TeaSet'])
j('指挥官……喝茶的时候，也要一直看着下一张牌吗？','指揮官……お茶を飲む時も、次のカードを見ていないと、だめですか？',"Commander... Do you have to keep watching the next card, even over tea?",'지휘관님…… 차를 마실 때도 계속 다음 카드를 봐야 하나요?','normal','gentle')
c('被发现了。','見つかってしまったね。',"You caught me.",'들켰네.')
j('刚才，雅努斯一直跟着您的指示。所以现在……也想请您听一次我的。','さっきは、ずっと指揮官の指示に従っていましたから。今度は……ジェーナスのお願いも、一つ聞いていただけますか？',"I followed your instructions back there. So now... would you listen to one request from me?",'아까는 계속 지휘관님의 지시를 따랐으니까요. 이번에는…… 제너스의 부탁도 하나 들어 주실래요?','shy','maid')
c('好。什么指示？','いいよ。どんな指示かな？',"All right. What are your orders?",'좋아. 어떤 지시일까?')
j('先把牌放下。然后……陪雅努斯坐一会儿。这样，才算好好休息。','まずは、カードを置いてください。それから……ジェーナスと、少し座っていてください。それで、ちゃんとお休みできます。',"First, put the cards down. Then... sit here with me for a little while. That would be a proper rest.",'먼저 카드를 내려놓아 주세요. 그리고…… 제너스와 조금만 앉아 있어 주세요. 그래야 제대로 쉴 수 있으니까요.','normal','maid')
n('我把牌移到身后。她确认了一遍，才满意似的低下头，在地图上的营火旁画了一只小杯子。','デッキを後ろへ移した。彼女は確かめてから、満足そうに地図の焚き火の横へ小さなカップを描いた。','I moved the deck behind me. She checked, then drew a small cup beside the campfire on our map.','덱을 뒤로 옮겼다. 그녀는 확인한 뒤 만족한 듯 지도 속 모닥불 옆에 작은 잔을 그렸다.',props=['Diary'])
c('这个也是路线记录？','それも道の記録？','Is that a route note too?','그것도 경로 기록이야?')
j('嗯。这里，您把最后一点水先给了雅努斯。还有这里……坐下以后，才发现我们一直把地图拿反了。','はい。ここでは、残りのお水を先にジェーナスへくれました。ここでは……座ってから、ずっと地図を逆さに見ていたと気づいて。',"Yes. Here, you gave me the last of the water. And here... we sat down and realized we'd been holding the map upside down.",'네. 여기서는 남은 물을 먼저 제너스에게 주셨어요. 또 여기서는…… 앉고 나서야 지도를 거꾸로 들고 있었다는 걸 알았죠.','smile','gentle')
c('这件事也记着？','それも覚えていたんだ。','You remembered that too?','그것도 기억하고 있었어?')
j('因为您那时候笑了……雅努斯就觉得，好像也没有那么糟糕。回到港区以后，也想把这些告诉贾维斯。','あの時、指揮官が笑ったから……そんなに悪いことばかりじゃないって、思えたんです。母港へ戻ったら、ジャーヴィスちゃんにも話したいです。',"You laughed then... It made things feel less awful. When we get back to port, I'd like to tell Jervis about these moments too.",'그때 지휘관님이 웃으셔서…… 그렇게 나쁜 일만 있는 건 아니라고 느꼈어요. 모항에 돌아가면 저비스에게도 이런 이야기를 해 주고 싶어요.','smile','gentle')
n('她在杯子旁画了两只猫，一只戴小皇冠，另一只戴着熟悉的帽子。','カップの横に二匹の猫を描いた。一匹には小さな王冠、もう一匹には見慣れた帽子。','She drew two cats beside the cup: one with a tiny crown, the other with a familiar cap.','잔 옆에 고양이 두 마리를 그렸다. 한 마리는 작은 왕관을, 다른 한 마리는 익숙한 모자를 썼다.',props=['Diary','CatSticker'])
c('为什么我这只这么严肃？','私の猫は、どうしてこんなに真面目な顔なの？','Why does my cat look so serious?','내 고양이는 왜 이렇게 진지해 보여?')
j('因为……它还在想，下一张该打什么牌。啊，雅努斯画得很像吗……？','だって……まだ、次に使うカードを考えているんです。あ、ジェーナス、似せて描けていますか……？',"Because... it's still thinking about the next card to play. Ah, does it look like you...?",'그야…… 아직 다음에 무슨 카드를 낼지 생각하고 있으니까요. 아, 제너스가 닮게 그렸나요……?','shy','shy')
n('我接过笔，把猫的嘴角改弯了一点。雅努斯轻轻笑出声，随后，木炭突然爆开一粒火星。','ペンを借り、猫の口元を少し曲げた。ジェーナスが小さく笑う。その時、炭がぱちんと火の粉を弾いた。',"I borrowed the pencil and curved the cat's mouth into a smile. Janus laughed softly. Then a piece of charcoal snapped.",'펜을 빌려 고양이의 입꼬리를 살짝 올렸다. 제너스가 작게 웃었다. 그 순간 숯에서 불똥이 탁 튀었다.',effect='spark',props=['Diary'])
j('呀啊……！指、指挥官……啊，只是木头。刚才一下子，又吓到了……','ひゃあっ……！し、指揮官……あ、薪の音でした。急だったから、またびっくりして……。',"Hyaah...! C-Commander... Oh, it was just the wood. It was so sudden, I startled again...",'히야앗……! 지, 지휘관님…… 아, 장작 소리였네요. 갑자기 나서 또 놀랐어요……','surprised','startled',effect='shake')
c('坐近一点。这边暖和。','もう少し近くへ。こっちの方が暖かい。',"Come a little closer. It's warmer here.",'조금 더 가까이 와. 이쪽이 따뜻해.')
j('谢、谢谢……手这样牵着，就安心一些。再坐一会儿，可以吗？','あ、ありがとうございます……こうして手をつないでいると、少し安心します。もう少し、座っていてもいいですか？',"Th-thank you... Holding your hand like this helps me feel safe. May we stay a little longer?",'가, 감사해요…… 이렇게 손을 잡고 있으니 조금 안심돼요. 조금만 더 앉아 있어도 될까요?','shy','shy',effect='lean')
c('当然。今天不用赶着把每一分钟都花在战斗上。','もちろん。今日は、一分一秒まで戦いに使わなくていい。',"Of course. We don't have to spend every minute fighting today.",'물론이지. 오늘은 매 순간을 전투에 쓰지 않아도 돼.')
n('她的肩膀轻轻碰着我的肩。她看向灯，又低头确认杯子，像在一项项检查自己的小小服务是否妥当。','肩がそっと触れ合う。彼女はランタンを見て、次にカップを確かめた。小さなおもてなしを、一つずつ確認しているようだった。',"Her shoulder brushed mine. She checked the lantern, then the cups, as if making sure every small part of her service was in order.",'그녀의 어깨가 내 어깨에 살짝 닿았다. 등불을 보고 잔을 확인하는 모습은 작은 접대 하나하나를 점검하는 듯했다.',props=['Lantern','TeaSet'])
j('在港区体验女仆的时候，雅努斯总怕做错事。可今天，能让您放下牌坐一会儿……好像也能算，帮上了一点忙。','母港でメイドを体験した時は、失敗が怖くてばかりで。でも今日は、カードを置いて座ってもらえました……少しは、お役に立てたでしょうか。',"During the maid experience day at port, I was always afraid of making mistakes. But today, I got you to put the cards down and sit... Maybe I helped a little.",'모항에서 메이드 체험을 할 때는 실수할까 봐 늘 걱정했어요. 그래도 오늘은 카드를 내려놓고 앉게 해 드렸으니…… 조금은 도움이 된 걸까요.','normal','maid')
c('帮了很大的忙。至少我现在知道，自己的地图也能拿反。','とても助かったよ。自分も地図を逆さに持つと、気づかせてもらえた。',"You helped a great deal. At least I know I can hold a map upside down too.",'정말 많이 도와줬어. 나도 지도를 거꾸로 들 수 있다는 걸 알게 됐잖아.')
j('呜……那一页，雅努斯可以不画得那么详细……','うぅ……そのページは、あまり詳しく描かない方が、いいでしょうか……。',"Ooh... I could leave that page a little less detailed...",'우으…… 그 페이지는 너무 자세히 그리지 않는 편이 좋을까요……','shy','shy')

scene='invitation'
c('说起来，你不是还有一件事，想告诉我吗？','そういえば、話したいことがあると言っていたね。',"You said there was something you wanted to tell me, didn't you?",'그러고 보니 내게 하고 싶은 말이 있다고 했지?')
j('……嗯。那个，请看这张……背面。','……はい。あの、このカードの……裏を見てください。',"...Yes. Um, please look at... the back of this card.",'……네. 저기, 이 카드의…… 뒷면을 봐 주세요.','shy','shy',props=['Date','Diary'])
n('她取出「约会」，揭开贴在背面的便笺。上面两行字被划掉了：“如果今天没有拖后腿……”与“如果指挥官有空的话……”','「デート」を取り出し、裏に貼ったメモを開く。二行が消されていた。「今日は足手まといにならなかったら……」「指揮官のお時間があれば……」','She took out Date and opened the note on its back. Two lines had been crossed out: "If I am not a burden today..." and "If the Commander has time..."','그녀는 「데이트」 뒷면에 붙인 메모를 펼쳤다. 두 줄에 취소선이 그어져 있었다. “오늘 방해가 되지 않았다면……” “지휘관님께 시간이 있으시다면……”',portrait=False,props=['Date','Diary'])
n('下面重新写着一句：“到了下一处营火，可以和指挥官约会吗？”','その下に、書き直した一文。「次の焚き火で、指揮官とデートしてもいいですか？」','Beneath them was a new line: "At the next campfire, may I ask the Commander on a date?"','그 아래에는 새로 쓴 한 문장이 있었다. “다음 모닥불에서 지휘관님과 데이트해도 될까요?”',portrait=False,props=['Date'])
c('这是刚才写的？','今、書いたの？','Did you just write this?','방금 쓴 거야?')
j('不是……遇见那只恶魔之前，就写好了。收到茶叶时，雅努斯就在想，如果找到安全的地方，也许可以和您一起喝。','いいえ……あの悪魔に会う前に、書いていました。茶葉をいただいた時、安全な所が見つかったら、一緒に飲めたらって、思って……。',"No... I wrote it before we met the demon. When I received the tea, I thought... perhaps we could drink it together somewhere safe.",'아니요…… 그 악마를 만나기 전에 써 뒀어요. 찻잎을 받았을 때, 안전한 곳을 찾으면 함께 마실 수 있지 않을까 생각해서……','shy','shy')
c('所以，你才让我别弄丢那张牌。看来是我抢先说出口了。','だから、なくさないでと言ったんだね。私が先に口にしてしまったのかな。',"So that's why you asked me not to lose it. It seems I said the words first.",'그래서 그 카드를 잃어버리지 말라고 했구나. 내가 먼저 말해 버린 셈이네.')
j('是雅努斯……又慢了一点。本来想准备好，再拿给您看的。可您先说了约会，就不知道该从哪里讲起了……','ジェーナスが……また少し、遅かったんです。ちゃんと準備してからお見せするつもりが、先にデートって言っていただいて、何から話せばいいか……。',"I was... a little too slow again. I meant to show you when everything was ready. But you called it a date first, and I didn't know where to begin...",'제너스가…… 또 조금 늦었어요. 준비를 마치고 보여 드리려 했는데, 먼저 데이트라고 말씀하셔서 어디서부터 이야기해야 할지……','worried','shy')
c('现在也可以说。我听着。','今でも大丈夫。聞いているよ。',"You can tell me now. I'm listening.",'지금 말해도 괜찮아. 듣고 있어.')
j('没关系的，雅努斯……已经一起喝过茶了……指挥官，下一次找到营火的时候，您还愿意……和雅努斯约会吗？','大丈夫よ、ジェーナス……もう一緒にお茶を飲めたんだから……指揮官、次の焚き火でも、ジェーナスと……デートしてくれますか？',"It's all right, Janus... We already had tea together... Commander, at the next campfire, would you... go on another date with me?",'괜찮아, 제너스…… 이미 함께 차도 마셨잖아…… 지휘관님, 다음 모닥불에서도 제너스와…… 데이트해 주실래요?','shy','shy')
c('我认真转过身，回答她的邀请。','彼女に向き直り、その誘いに答えた。','I turned toward her and answered her invitation.','그녀를 마주 보고 초대에 답했다.',choices=[
 dict(zhs='愿意。下一次的茶，我来准备。',jpn='喜んで。次のお茶は私が用意するよ。',eng="Gladly. I'll prepare the tea next time.",kor='물론이지. 다음 차는 내가 준비할게.'),
 dict(zhs='愿意。下次早点告诉我，我们一起准备。',jpn='もちろん。次は早めに教えて、一緒に準備しよう。',eng="Of course. Tell me earlier next time; we'll prepare it together.",kor='물론이지. 다음에는 일찍 말해 줘. 함께 준비하자.')])
j('还、还有下一次……嗯！那雅努斯来找能放杯子的地方。下次，也会认真找的。','つ、次もあるんですね……はい！ではジェーナスが、カップを置ける場所を探します。次も、ちゃんと探しますね。',"Th-there will be a next time... Yes! Then I'll find somewhere to set the cups. I'll look carefully again.",'다, 다음에도 있군요…… 네! 그럼 제너스가 잔을 놓을 곳을 찾을게요. 다음에도 꼼꼼히 찾을게요.','smile','surprised')
n('她没有再把邀请藏回背面，而是端端正正夹进日记的正页。','今度は誘いのメモを裏へ隠さず、日記のページにきちんと挟んだ。','This time she did not hide the invitation on the back. She placed it neatly in the diary itself.','이번에는 초대장을 뒷면에 숨기지 않고 일기 본문에 단정히 끼워 넣었다.',props=['Diary','Date'])
j('有「书与笔」在，先记下来，也不会耽误休息。今天这一页……想好好留下。','「本とペン」があるので、先に書いても、お休みはできます。今日のページは……大切に残したいです。',"With Book and Pen, we can write first and still rest. I want to... keep today's page safe.",'「책과 펜」이 있으니 먼저 적어도 쉴 수 있어요. 오늘 이 페이지는…… 소중히 남기고 싶어요.','smile','gentle',props=['BookAndPen','Date'])
n('我替她压住纸角。标题写着“尖塔里的第一次约会”。那张卡牌旁，也添上了一枚「珍藏」的标记。','紙の端を押さえる。見出しは「塔での初めてのデート」。カードの横にも「大切な一枚」の印が添えられた。','I held the page steady. Its heading read, "Our first date in the Spire." A Collection mark was added beside the card.','종이 모서리를 눌러 주었다. 제목은 “첨탑에서의 첫 데이트”였다. 카드 옆에도 「소중한 보관」의 표시가 더해졌다.',portrait=False,props=['Date','Diary'])
j('以后翻到这里，就能想起……原来在这样的地方，也可以和您一起，度过这么好的时间。','ここを開けば、思い出せますね……こんな場所でも、指揮官と一緒に、素敵な時間を過ごせたって。',"Whenever we open this page, we'll remember... Even in a place like this, we spent such a lovely time together.",'이 페이지를 펼칠 때마다 떠올릴 수 있겠죠…… 이런 곳에서도 지휘관님과 함께 좋은 시간을 보냈다는 걸요.','smile','gentle')

scene='drowsy'
n('她看着自己写下的字，笔尖却迟迟没有再落下。杯里茶已少了大半，那只旧杯子被她小心摆在一旁。','書いた文字を見つめたまま、ペン先が止まった。お茶は随分減り、古いカップがそっと脇へ置かれていた。','She stared at the words, her pen hovering. Most of her tea was gone, and the old cup sat carefully to one side.','그녀는 자신이 쓴 글씨를 바라보며 펜 끝을 멈췄다. 차는 꽤 줄어 있었고 낡은 잔은 옆에 조심스럽게 놓여 있었다.',props=['TeaCup','Diary'])
j('……指挥官？日记上的字，好像在晃。能帮雅努斯……压一下纸吗？','……指揮官？日記の字が、揺れているみたいです。ジェーナスの代わりに……紙を押さえてくれますか？',"...Commander? The words seem to be moving. Could you... hold the page steady for me?",'……지휘관님? 일기 속 글씨가 흔들리는 것 같아요. 제너스 대신…… 종이를 눌러 주실래요?','worried','sleepy',effect='sway')
c('我按住了。现在呢？','押さえたよ。今はどう？',"I'm holding it. How about now?",'누르고 있어. 이제는 어때?')
j('奇怪……明明没有动了。头也有一点晕……是不是，茶泡得太浓了……','おかしいですね……動いていないのに。少し、頭もくらくらして……お茶を、濃くしすぎたんでしょうか……。',"That's strange... It's still now, but my head feels a little dizzy... Did I brew the tea too strong...?",'이상하네요…… 움직이지 않는데도요. 머리도 조금 어지럽고…… 차를 너무 진하게 우렸을까요……','worried','sleepy',effect='sway')
n('我接过杯子，将水壶也放远。那歪斜的釉色在火光下格外醒目。雅努斯盯着它，像是忽然想起了什么。','カップを受け取り、ポットも遠ざけた。炎に照らされ、むらのある釉薬が目立つ。それを見たジェーナスが、ふと何かを思い出した。','I took the cup and moved the pot away. Its uneven glaze stood out in the firelight. Janus stared at it, as if something had suddenly come back to her.','잔을 받아 주고 주전자도 멀리 놓았다. 불빛 아래 얼룩진 유약이 유난히 눈에 띄었다. 그것을 보던 제너스가 문득 무언가 떠올린 듯했다.',props=['TeaCup'])
j('啊……那位老爷爷，说自己是……茶艺大师。','あ……あのおじいさん、自分は……茶人だって。',"Ah... That old gentleman said he was... the Tea Master.",'아…… 그 할아버지가 자기는…… 차의 명인이라고 하셨어요.','surprised','sleepy')
c('送茶叶的人？','茶葉をくれた人？','The man who gave you the tea?','찻잎을 준 분?')
j('嗯……雅努斯说，想把金币留下，暂时不点茶。他笑得很和气，就把杯子和茶叶，递了过来……','はい……金貨は残したいので、お茶はいりませんって言ったら。にこにこしながら、カップと茶葉を渡してくれて……。',"Yes... I said I wanted to save our gold and wouldn't order tea. He smiled so kindly, then handed me the cup and leaves...",'네…… 골드를 남기고 싶어서 차는 주문하지 않겠다고 했더니, 다정하게 웃으시며 잔과 찻잎을 건네주셨어요……','normal','sleepy')
j('那时候，门忽然“砰”地关上……呜，雅努斯被吓到了，只顾着道谢，没听清最后的名字……','その時、扉が急にばたんって……うぅ、びっくりして、お礼を言うのに必死で、最後の名前が聞き取れなくて……。',"Then the door suddenly slammed... Ooh, I was startled and so busy thanking him that I missed the name at the end...",'그때 문이 갑자기 쾅 닫혀서…… 우으, 놀라서 감사 인사에 정신이 팔렸어요. 마지막 이름은 잘 못 들었고요……','worried','sleepy')
n('我翻开茶包压在下面的折角。几枚藏住的字，终于完整地露出——「无礼之茶」。','包みの下に折り込まれた端を開く。隠れていた名が、ようやく読めた――「無作法茶」。','I unfolded the flap tucked beneath the packet. At last the hidden name was fully visible: Tea of Discourtesy.','꾸러미 아래에 접힌 모서리를 펼쳤다. 가려져 있던 이름이 마침내 보였다. 「무례함의 차」.',portrait=False,props=['TeaReveal','Dazed'])
j('无礼……？可是，雅努斯明明……有好好道谢……','無作法……？でもジェーナス、ちゃんと……お礼、言ったのに……。',"Discourtesy...? But I did... thank him properly...",'무례……? 하지만 제너스는 분명…… 감사 인사를 드렸는데……','worried','sleepy')
c('我知道。名字是他起的，你已经很有礼貌了。','分かっているよ。名前をつけたのはあの人だ。君はちゃんと丁寧だった。',"I know. He chose the name. You were perfectly polite.",'알고 있어. 이름은 그분이 붙인 거야. 너는 충분히 예의 바르게 행동했어.')
n('她似乎想再解释，身体却轻轻一晃。我托住她的肩，接住滑落的笔。她攥着我的袖口，顺着手臂，靠进了怀里。','何か言おうとした体が、ふらりと傾いた。肩を支え、落ちたペンを受け止める。彼女は袖をつかみ、腕に沿って胸元へ身を預けた。','She tried to explain, then swayed. I supported her shoulder and caught the slipping pen. Gripping my sleeve, she settled against me.','더 설명하려던 그녀의 몸이 가볍게 기울었다. 어깨를 받치고 미끄러진 펜을 잡아 주었다. 그녀는 내 소매를 쥔 채 팔을 따라 품에 기대었다.',effect='cuddle',props=['Diary'],expression='worried')
j('对不起……好不容易准备了约会，还是……给您添麻烦了……','ごめんなさい……せっかくデートの準備をしたのに、また……お手間をかけてしまって……。',"I'm sorry... I finally prepared our date, and now... I'm troubling you again...",'죄송해요…… 모처럼 데이트를 준비했는데 또…… 폐를 끼쳐 버려서……','worried','sleepy')
c('杯子没洒，日记也写好了。今天已经很好了。靠着我，休息吧。','お茶はこぼれていないし、日記も書けた。今日は十分素敵だったよ。そのまま、休もう。',"Nothing spilled, and the diary is written. Today was lovely. Lean on me and rest.",'차도 쏟지 않았고 일기도 다 썼어. 오늘은 정말 좋았어. 내게 기대서 쉬어.')
n('眩晕和一路积攒的疲倦涌上来。她努力抬着眼睛，手指却已慢慢放松。','めまいと旅の疲れが押し寄せる。まぶたを持ち上げようとするが、指先はゆっくりほどけていく。','Dizziness mingled with the weariness of our journey. She tried to lift her eyelids, but her fingers were already relaxing.','어지러움과 여정의 피로가 함께 밀려왔다. 그녀는 눈을 뜨려 애썼지만 손가락은 천천히 풀리고 있었다.',effect='cuddle',props=[])
j('那……下一次，还可以……？','それじゃ……次も、また……いいですか……？',"Then... may we still... have a next time...?",'그럼…… 다음에도…… 괜찮을까요……?','shy','sleepy')
c('可以。下次我们一起准备，也一起看清茶的名字。','もちろん。次は一緒に用意して、お茶の名前も確かめよう。',"Yes. Next time we'll prepare it together—and read the name of the tea together too.",'물론이지. 다음에는 함께 준비하고 차 이름도 같이 확인하자.')
j('嗯……那这次，先借指挥官的肩膀……一点点……','はい……では今は、指揮官の肩を……少しだけ、お借りします……。',"Yes... For now, I'll borrow your shoulder... just a little...",'네…… 그럼 지금은 지휘관님의 어깨를…… 조금만 빌릴게요……','smile','sleepy')
scene='sleep'
n('最后几个字融进了营火声里。我替她盖好披风，将那包茶收到另一侧。这场精心准备的约会，终于以意料之外的方式进入了「休息」。','最後の言葉が焚き火の音に溶けた。外套をかけ、茶葉は反対側へしまう。丁寧に準備したデートは、思いがけない形で「休息」へと移った。','Her final words faded into the fire. I covered her with the cloak and put the tea away. Our carefully planned date had finally turned into Rest, though not quite as intended.','마지막 말이 모닥불 소리에 녹아들었다. 외투를 덮어 주고 찻잎은 반대편에 치웠다. 정성껏 준비한 데이트는 예상치 못한 방식으로 「휴식」에 접어들었다.',effect='cuddle',expression='smile',props=[])
n('自己的杯里还剩大半杯茶。在“第一次约会”下面，我添上一行：“下次带两只配套的杯子。茶叶一起选。”','私のカップには、まだお茶が大半残っている。「初めてのデート」の下に書き足した。「次はおそろいのカップを二つ。茶葉は一緒に選ぶ。」','Most of my tea still remained. Beneath "Our first date," I added: "Bring two matching cups next time. Choose the tea together."','내 잔에는 아직 차가 많이 남아 있었다. “첫 데이트” 아래 한 줄을 더했다. “다음에는 같은 잔 두 개. 찻잎은 함께 고르기.”',portrait=False,props=['Diary'])
n('怀里的雅努斯已经睡着，嘴角留着浅浅的笑。我没有急着合上日记。让这一页，再暖一会儿。','胸元のジェーナスはもう眠り、口元には淡い笑みが残っていた。日記はすぐには閉じず、このページをもう少しだけ、温めておいた。','Janus slept against me, a faint smile still on her lips. I left the diary open a little longer. Let this page stay warm for a while.','품에 안긴 제너스는 잠들었고 입가에는 옅은 미소가 남아 있었다. 일기는 서둘러 덮지 않았다. 이 페이지가 조금만 더 따뜻하도록.',expression='smile',props=[])
n('第二章 · 完','第二章・完','End of Chapter 2','제2장 끝',portrait=False,end_chapter=True)

def finish():
    output=ROOT/'JanusSpire2/story/chapter02.json'
    old=json.loads(output.read_text(encoding='utf-8')) if output.exists() else {'lines':[]}
    old={line['id']:line for line in old['lines']}
    for line in lines:
        previous=old.get(line['id'],{})
        if previous.get('text',{}).get('jpn')==line['text']['jpn'] and 'voice_seconds' in previous:
            line['voice_seconds']=previous['voice_seconds']
    art='res://JanusSpire2/images/story/chapter02/'
    maid_faces={name:art+'maid_face_'+name+'.png' for name in ['shy','worried','sleep','surprised']}
    maid_faces['smile']=maid_faces['shy']
    profiles={
        'default':dict(body='res://JanusSpire2/images/ui/battle_rewards/yanusi_painting.png',size=[1312,1440],face_position=[530,312],face_size=[150,146],origin=[40,30],scale=.82,faces={name:'res://JanusSpire2/images/story/face_'+name+'.png' for name in ['shy','worried','smile','surprised']}),
        'maid':dict(body='res://JanusSpire2/images/ui/battle_rewards/yanusi_5_painting.png',size=[947,1330],face_position=[323,432],face_size=[201,166],origin=[80,-210],scale=1.18,faces=maid_faces)
    }
    scenes={}
    for name in ['battle','rest','changing','maid','tea','quiet','invitation','drowsy','sleep']:
        scenes[name]=dict(background=art+('battle.jpg' if name=='battle' else 'changing.jpg' if name=='changing' else 'camp.jpg'),profile='default' if name in ['battle','rest','changing'] else 'maid',lighten=name not in ['battle','changing'],blackout=name=='changing')
    props={}
    for name,identifier in [('MoonAndFlowers','MOON_AND_FLOWERS'),('Date','DATE'),('CatCatGathering','CAT_CAT_GATHERING'),('CatSticker','CAT_STICKER'),('LittleDevil','LITTLE_DEVIL'),('Opportunity','OPPORTUNITY')]:
        labels={lang:json.loads((ROOT/f'JanusSpire2/localization/{lang}/cards.json').read_text(encoding='utf-8'))[f'JANUS_SPIRE2_CARD_{identifier}.title'] for lang in ['zhs','eng','jpn','kor']}
        props[name]=dict(texture=f'res://JanusSpire2/images/cards/{name}.png',label=labels,kind='card')
    for name,texture,labels in [
        ('Diary','res://JanusSpire2/images/piles/Diary.png',['日记','Diary','日記','일기']),
        ('TeaCup',art+'tea_cup.png',['小茶杯','Little Cup','小さなカップ','작은 찻잔']),
        ('TeaSet',art+'tea_set.png',['营火茶会','Campfire Tea','焚き火のお茶会','모닥불 티타임']),
        ('Biscuit','res://JanusSpire2/images/relics/big/YummyCookie_Janus.png',['两块饼干','Biscuits','ビスケット','비스킷']),
        ('Lantern',art+'lantern.png',['提灯','Lantern','ランタン','등불']),
        ('BookAndPen','res://JanusSpire2/images/relics/big/BookAndPen.png',['书与笔','Book and Pen','本とペン','책과 펜']),
        ('TeaReveal',art+'tea_cup.png',['无礼之茶','Tea of Discourtesy','無作法茶','무례함의 차']),
        ('Dazed','res://images/packed/card_portraits/status/dazed.png',['晕眩','Dazed','めまい','어지러움'])
    ]:props[name]=dict(texture=texture,label=dict(zip(['zhs','eng','jpn','kor'],labels)),kind='prop')
    chapter=dict(id='chapter02',title=dict(zhs='第二章 · 下一处营火',jpn='第二章・次の焚き火で',eng='Chapter 2 · At the Next Campfire',kor='제2장 · 다음 모닥불에서'),voice_root='res://JanusSpire2/audio/story/chapter02/',portrait_profiles=profiles,scenes=scenes,props=props,opponent=dict(texture=art+'knowledge_demon.png',label=dict(zhs='知识恶魔',jpn='知識の悪魔',eng='Knowledge Demon',kor='지식의 악마')),lines=lines)
    output.write_text(json.dumps(chapter,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(f'{len(lines)} entries; {sum("voice" in line for line in lines)} voiced lines')

if __name__=='__main__':finish()
