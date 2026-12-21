using Ashbound.Application;
using Ashbound.Domain;
using UnityEngine;

namespace Ashbound.Unity
{
    /// <summary>숲 지역 전투 표시와 이동을 담당한다. 확정된 처분은 세션에서만 읽는다.</summary>
    internal sealed class ForestEncounter
    {
        private readonly SpriteRenderer[] _views = new SpriteRenderer[3];
        private readonly ForestOpponent[] _actors = new ForestOpponent[3];
        private readonly EnemySettings _rules;
        private GameSession _session;

        internal ForestEncounter(Transform woods,Texture2D sheet,EnemySettings rules)
        {
            _rules=rules;
            for(int i=0;i<3;i++)
            {
                var actor=new GameObject(rules.At(i).label);
                actor.transform.SetParent(woods,false);
                var view=actor.AddComponent<SpriteRenderer>();
                view.sprite=Sprite.Create(sheet,new Rect(i*16,0,16,24),new Vector2(.5f,0),16,0,SpriteMeshType.FullRect);
                view.sortingOrder=3;
                _views[i]=view;
            }
        }

        internal void Bind(GameSession session)
        {
            _session=session;
            for(int i=0;i<3;i++)
            {
                var rule=_rules.At(i);
                _actors[i]=new ForestOpponent(rule.health,rule.surrender);
                _views[i].transform.localPosition=rule.home;
                _views[i].enabled=session.Outcome(i)==0;
            }
        }

        internal void Step(Vector2 player,bool spare,float dt)
        {
            for(int i=0;i<3;i++)
            {
                if (_session.Outcome(i)!=0) continue;
                var actor=_actors[i];
                var rule=_rules.At(i);
                var view=_views[i];
                Vector2 pos=view.transform.localPosition;
                float distance=Vector2.Distance(player,pos);
                actor.Sense(distance,Vector2.Distance(pos,rule.home),rule.notice,rule.leash);
                if(actor.State==EnemyState.Surrender)
                {
                    view.transform.localScale=new Vector3(1,.7f,1);
                    if(spare && distance<=1.5f && actor.Spare())
                    {
                        _session.Resolve(i,true);
                        view.enabled=false;
                        spare=false;
                    }
                    continue;
                }
                view.transform.localScale=Vector3.one;
                Vector2 goal=actor.State==EnemyState.Return ? rule.home :
                    actor.State==EnemyState.Chase && distance>.65f ? player : pos;
                view.flipX=goal.x<pos.x;
                view.transform.localPosition=Vector2.MoveTowards(pos,goal,dt*rule.speed);
            }
        }

        internal int Strike(AttackSwing swing,Vector2 player,Vector2 aim,float reach,float dot,int damage)
        {
            int hits=0;
            for(int i=0;i<3;i++)
            {
                if(_session.Outcome(i)!=0) continue;
                var view=_views[i];
                Vector2 offset=(Vector2)view.transform.localPosition-player;
                if(!swing.Hit(view.GetInstanceID(),offset.magnitude,offset==Vector2.zero ? 1 :
                    Vector2.Dot(aim,offset.normalized),reach,dot) || !_actors[i].Hit(damage)) continue;
                hits++;
                if(_actors[i].State==EnemyState.Dead) { _session.Resolve(i,false); view.enabled=false; }
            }
            return hits;
        }

        internal void Draw(Camera camera)
        {
            for(int i=0;i<3;i++)
            {
                if(!_views[i].enabled || _actors[i]?.State!=EnemyState.Surrender) continue;
                Vector3 point=camera.WorldToScreenPoint(_views[i].transform.position);
                GUI.Box(new Rect(point.x-74,Screen.height-point.y-48,148,24),"F / R3    SPARE");
            }
        }

        internal void Release()
        {
            foreach(var view in _views) if(view) Object.Destroy(view.sprite);
        }
    }
}
