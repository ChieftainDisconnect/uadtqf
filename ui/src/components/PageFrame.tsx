import type {ReactNode} from 'react';
import {Layout, LayoutContent, LayoutHeader} from '@astryxdesign/core/Layout';
import {HStack, StackItem, VStack} from '@astryxdesign/core/Stack';
import {Heading, Text} from '@astryxdesign/core/Text';

/** Shared page frame: title, one-line description and actions over a scrolling body. */
export function PageFrame({
  title,
  description,
  actions,
  children,
}: {
  title: string;
  description?: ReactNode;
  actions?: ReactNode;
  children: ReactNode;
}) {
  return (
    <Layout
      height="fill"
      contentWidth={1200}
      header={
        <LayoutHeader padding={6} paddingBlockEnd={4}>
          <HStack wrap="wrap" gap={3} vAlign="end">
            <StackItem size="fill">
              <VStack gap={1}>
                <Heading level={1}>{title}</Heading>
                {description && (
                  <Text type="body" color="secondary">
                    {description}
                  </Text>
                )}
              </VStack>
            </StackItem>
            {actions && (
              <HStack gap={2} wrap="wrap">
                {actions}
              </HStack>
            )}
          </HStack>
        </LayoutHeader>
      }
      content={
        <LayoutContent role="main" padding={6}>
          <VStack gap={5}>{children}</VStack>
        </LayoutContent>
      }
    />
  );
}
