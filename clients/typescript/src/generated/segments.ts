import type { Send } from '../connection.ts';
import type { Segment, SegmentDraft, SegmentList } from './models.ts';

export const segments = (send: Send) => ({
  listSegments: (siteId: string): Promise<SegmentList> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/segments`),
  createSegment: (siteId: string, draft: SegmentDraft): Promise<Segment> =>
    send('POST', `sites/${encodeURIComponent(siteId)}/segments`, { body: draft }),
  getSegment: (siteId: string, segmentId: string): Promise<Segment> =>
    send('GET', `sites/${encodeURIComponent(siteId)}/segments/${encodeURIComponent(segmentId)}`),
  changeSegment: (siteId: string, segmentId: string, draft: SegmentDraft): Promise<Segment> =>
    send('PUT', `sites/${encodeURIComponent(siteId)}/segments/${encodeURIComponent(segmentId)}`, { body: draft }),
  deleteSegment: (siteId: string, segmentId: string): Promise<void> =>
    send('DELETE', `sites/${encodeURIComponent(siteId)}/segments/${encodeURIComponent(segmentId)}`),
});
